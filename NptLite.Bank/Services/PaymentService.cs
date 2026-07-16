using NptLite.Bank.Data;
using NptLite.Bank.Models;
using NptLite.Bank.Repositories;
using NptLite.Bank.Telegram;
using NptLite.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace NptLite.Bank.Services;

public class PaymentService : IPaymentService
{
    private readonly BankDbContext _db;
    private readonly IClientRepository _clientRepo;
    private readonly IAccountRepository _accountRepo;
    private readonly ITransactionRepository _txRepo;
    private readonly INptBankRepository _nptRepo;
    private readonly IGnsApiClient _gnsApi;
    private readonly ICommissionCalculator _commission;
    private readonly IBankTelegramService _telegram;
    private readonly ILogger<PaymentService> _logger;

    public PaymentService(
        BankDbContext db, IClientRepository clientRepo, IAccountRepository accountRepo,
        ITransactionRepository txRepo, INptBankRepository nptRepo, IGnsApiClient gnsApi,
        ICommissionCalculator commission, IBankTelegramService telegram, ILogger<PaymentService> logger)
    {
        _db = db; _clientRepo = clientRepo; _accountRepo = accountRepo;
        _txRepo = txRepo; _nptRepo = nptRepo; _gnsApi = gnsApi;
        _commission = commission; _telegram = telegram; _logger = logger;
    }

    public async Task ProcessNptAsync(NptBank npt)
    {
        // Шаг 1 — клиент
        var client = await _clientRepo.FindByTinAsync(npt.Tin);
        if (client == null)
        {
            npt.InternalStatus = NptInternalStatus.ErrorClientNotFound;
            await _nptRepo.UpdateAsync(npt);
            _logger.LogWarning("Клиент ИНН {Tin} не найден — НПТ {Num}", npt.Tin, npt.Number);
            return;
        }

        // Шаг 2 — счёт
        var account = await _accountRepo.GetFirstByClientIdAsync(client.Id);
        if (account == null)
        {
            npt.InternalStatus = NptInternalStatus.ErrorAccountNotFound;
            await _nptRepo.UpdateAsync(npt);
            return;
        }

        // Шаг 3 — блокировка
        if (account.IsBlocked)
        {
            npt.InternalStatus = NptInternalStatus.ErrorAccountBlocked;
            await _nptRepo.UpdateAsync(npt);
            return;
        }

        // Шаг 4 — актуальный статус в ГНС
        GnsNptDetailDto? detail;
        try { detail = await _gnsApi.GetNptDetailAsync(npt.Number); }
        catch { _logger.LogWarning("ГНС недоступна для {Num}, пропускаем", npt.Number); return; }

        if (detail == null || detail.Status == 3)
        {
            npt.InternalStatus = NptInternalStatus.ClosedExternally;
            await _nptRepo.UpdateAsync(npt);
            return;
        }

        // Шаг 5 — остаток
        decimal remain = detail.DebtSum - detail.PaidSum;
        if (remain <= 0)
        {
            npt.InternalStatus = NptInternalStatus.ClosedExternally;
            await _nptRepo.UpdateAsync(npt);
            return;
        }

        // Шаг 6 — комиссия + сумма к списанию (полная или частичная)
        decimal fee = _commission.Calculate(remain);
        decimal amountToPay;

        if (account.Balance >= remain + fee)
        {
            // Хватает на весь долг + комиссию
            amountToPay = remain;
        }
        else if (account.Balance > fee)
        {
            // Не хватает на весь долг, но хватает хотя бы на комиссию —
            // платим максимум, что позволяет баланс (частичная оплата)
            amountToPay = account.Balance - fee;
        }
        else
        {
            // Баланс не покрывает даже комиссию — ждём пополнения
            npt.InternalStatus = NptInternalStatus.WaitingFunds;
            await _nptRepo.UpdateAsync(npt);
            _logger.LogInformation("НПТ {Num}: баланс {Bal} недостаточен даже для комиссии {Fee}", npt.Number, account.Balance, fee);
            return;
        }

        // Шаг 7 — атомарное списание
        await using var dbTx = await _db.Database.BeginTransactionAsync();
        try
        {
            account.Balance -= amountToPay + fee;
            _db.Accounts.Update(account);
            await _db.BankTransactions.AddRangeAsync(
                new BankTransaction { NptBankId = npt.Id, AccountId = account.Id, Amount = fee,        FromAccount = account.Id.ToString(), ToAccount = "TRANSIT", Type = "Commission",  CreatedAt = DateTime.UtcNow },
                new BankTransaction { NptBankId = npt.Id, AccountId = account.Id, Amount = amountToPay, FromAccount = account.Id.ToString(), ToAccount = "GNS",     Type = "TaxPayment", CreatedAt = DateTime.UtcNow }
            );
            await _db.SaveChangesAsync();
            await dbTx.CommitAsync();
        }
        catch (Exception ex)
        {
            await dbTx.RollbackAsync();
            _logger.LogError(ex, "Ошибка списания для {Num}", npt.Number);
            throw;
        }

        // Шаг 8 — подтверждение в ГНС
        var result = await _gnsApi.SendPaymentAsync(npt.Number, amountToPay);

        if (result == null)
        {
            npt.InternalStatus = NptInternalStatus.WaitingGnsConfirmation;
            npt.RetryCount = 0;
            npt.LastRetryAt = null;
            await _nptRepo.UpdateAsync(npt);
            _logger.LogWarning("ГНС не ответила для {Num} — WaitingGnsConfirmation", npt.Number);
            return;
        }

        if (result.Success)
        {
            if (result.NewStatus == 3)
            {
                npt.InternalStatus = NptInternalStatus.Paid;
                await _nptRepo.UpdateAsync(npt);
                await _telegram.SendReceiptAsync(new ReceiptDto(npt.Number, client.Tin, client.FullName, amountToPay, fee, amountToPay + fee, DateTime.UtcNow));
                _logger.LogInformation("НПТ {Num} ОПЛАЧЕН ПОЛНОСТЬЮ", npt.Number);
            }
            else
            {
                // Частичная оплата принята ГНС (статус 4) — НПТ возвращается
                // в очередь WaitingFunds, чтобы при следующем пополнении баланса
                // Worker 2 доплатил остаток сам, без ручного вмешательства.
                npt.InternalStatus = NptInternalStatus.WaitingFunds;
                await _nptRepo.UpdateAsync(npt);
                _logger.LogInformation("НПТ {Num}: частичная оплата {Sum} принята, ждём остаток", npt.Number, amountToPay);
            }
        }
        else
        {
            _logger.LogWarning("ГНС отвергла платёж {Num}: {Err}", npt.Number, result.Error);
            await using var compTx = await _db.Database.BeginTransactionAsync();
            try
            {
                account.Balance += amountToPay + fee;
                _db.Accounts.Update(account);
                await _txRepo.MarkReversedByNptBankIdAsync(npt.Id);
                npt.InternalStatus = NptInternalStatus.ClosedExternally;
                await _nptRepo.UpdateAsync(npt);
                await _db.SaveChangesAsync();
                await compTx.CommitAsync();
            }
            catch (Exception ex)
            {
                await compTx.RollbackAsync();
                _logger.LogError(ex, "Ошибка компенсации для {Num}", npt.Number);
            }
        }
    }

    public async Task RetryConfirmationAsync(NptBank npt)
    {
        if (npt.RetryCount >= 3) { _logger.LogError("Исчерпаны ретраи для {Num}", npt.Number); return; }

        npt.RetryCount++;
        npt.LastRetryAt = DateTime.UtcNow;
        await _nptRepo.UpdateAsync(npt);

        GnsNptDetailDto? detail;
        try { detail = await _gnsApi.GetNptDetailAsync(npt.Number); }
        catch { return; }

        if (detail == null || detail.Status == 3 || detail.DebtSum - detail.PaidSum <= 0)
        {
            npt.InternalStatus = NptInternalStatus.ClosedExternally;
            await _nptRepo.UpdateAsync(npt);
            return;
        }

        decimal remain = detail.DebtSum - detail.PaidSum;
        var result = await _gnsApi.SendPaymentAsync(npt.Number, remain);
        if (result == null) return;

        if (result.Success)
        {
            var client = await _clientRepo.FindByTinAsync(npt.Tin);
            decimal fee = _commission.Calculate(remain);

            if (result.NewStatus == 3)
            {
                npt.InternalStatus = NptInternalStatus.Paid;
                await _nptRepo.UpdateAsync(npt);
                await _telegram.SendReceiptAsync(new ReceiptDto(
                    npt.Number, client?.Tin ?? npt.Tin, client?.FullName ?? "-", remain, fee, remain + fee, DateTime.UtcNow));
            }
            else
            {
                npt.InternalStatus = NptInternalStatus.WaitingFunds;
                await _nptRepo.UpdateAsync(npt);
            }
        }
        else
        {
            npt.InternalStatus = NptInternalStatus.ClosedExternally;
            await _nptRepo.UpdateAsync(npt);
        }
    }
}