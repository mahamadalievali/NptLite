using NptLite.Bank.Data;
using NptLite.Bank.Models;
using NptLite.Bank.Repositories;
using NptLite.Bank.Telegram;
using NptLite.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace NptLite.Bank.Services;

/// <summary>
/// Сервис для обработки платежей в системе НПТ (Накопительно-пенсионная система).
/// Отвечает за полный цикл оплаты: проверка клиента, списание средств, взаимодействие с ГНС.
/// </summary>
/// <remarks>
/// Основные сценарии:
/// - Обработка нового НПТ (ProcessNptAsync)
/// - Повторная попытка подтверждения (RetryConfirmationAsync)
/// </remarks>
public class PaymentService : IPaymentService
{
    // ============================================================
    // ЗАВИСИМОСТИ
    // ============================================================
    private readonly BankDbContext _db;
    private readonly IClientRepository _clientRepo;
    private readonly IAccountRepository _accountRepo;
    private readonly ITransactionRepository _txRepo;
    private readonly INptBankRepository _nptRepo;
    private readonly IGnsApiClient _gnsApi;
    private readonly ICommissionCalculator _commission;
    private readonly IBankTelegramService _telegram;
    private readonly ILogger<PaymentService> _logger;

    /// <summary>
    /// Конструктор сервиса. Получает все зависимости через Dependency Injection.
    /// </summary>
    public PaymentService(
        BankDbContext db, IClientRepository clientRepo, IAccountRepository accountRepo,
        ITransactionRepository txRepo, INptBankRepository nptRepo, IGnsApiClient gnsApi,
        ICommissionCalculator commission, IBankTelegramService telegram, ILogger<PaymentService> logger)
    {
        _db = db; _clientRepo = clientRepo; _accountRepo = accountRepo;
        _txRepo = txRepo; _nptRepo = nptRepo; _gnsApi = gnsApi;
        _commission = commission; _telegram = telegram; _logger = logger;
    }

    // ============================================================
    // ОСНОВНОЙ МЕТОД ОБРАБОТКИ НПТ
    // ============================================================

    /// <summary>
    /// Обрабатывает банк НПТ: проверяет клиента, счет, баланс, отправляет платеж в ГНС.
    /// </summary>
    /// <param name="npt">Объект банка НПТ для обработки</param>
    /// <remarks>
    /// Пошаговый процесс:
    /// 1. Поиск клиента по ИНН
    /// 2. Поиск счета клиента
    /// 3. Проверка блокировки счета
    /// 4. Получение актуального статуса из ГНС
    /// 5. Расчет остатка задолженности
    /// 6. Расчет комиссии и суммы к оплате
    /// 7. Атомарное списание средств (транзакция БД)
    /// 8. Отправка платежа в ГНС
    /// 9. Обработка результата платежа
    /// </remarks>
    public async Task ProcessNptAsync(NptBank npt)
    {
        // ============================================================
        // Шаг 1: Поиск клиента по ИНН
        // ============================================================
        var client = await _clientRepo.FindByTinAsync(npt.Tin);
        if (client == null)
        {
            // Клиент не найден - устанавливаем статус ошибки
            npt.InternalStatus = NptInternalStatus.ErrorClientNotFound;
            await _nptRepo.UpdateAsync(npt);
            _logger.LogWarning("Клиент ИНН {Tin} не найден — НПТ {Num}", npt.Tin, npt.Number);
            return;
        }

        // ============================================================
        // Шаг 2: Поиск счета клиента
        // ============================================================
        var account = await _accountRepo.GetFirstByClientIdAsync(client.Id);
        if (account == null)
        {
            // Счет не найден - устанавливаем статус ошибки
            npt.InternalStatus = NptInternalStatus.ErrorAccountNotFound;
            await _nptRepo.UpdateAsync(npt);
            return;
        }

        // ============================================================
        // Шаг 3: Проверка блокировки счета
        // ============================================================
        if (account.IsBlocked)
        {
            // Счет заблокирован - нельзя проводить операции
            npt.InternalStatus = NptInternalStatus.ErrorAccountBlocked;
            await _nptRepo.UpdateAsync(npt);
            return;
        }

        // ============================================================
        // Шаг 4: Получение актуального статуса из ГНС
        // ============================================================
        GnsNptDetailDto? detail;
        try 
        { 
            detail = await _gnsApi.GetNptDetailAsync(npt.Number); 
        }
        catch 
        { 
            // ГНС недоступна - пропускаем обработку в этом цикле
            _logger.LogWarning("ГНС недоступна для {Num}, пропускаем", npt.Number); 
            return; 
        }

        // Если банк не найден в ГНС или закрыт (статус 3)
        if (detail == null || detail.Status == 3)
        {
            npt.InternalStatus = NptInternalStatus.ClosedExternally;
            await _nptRepo.UpdateAsync(npt);
            return;
        }

        // ============================================================
        // Шаг 5: Расчет остатка задолженности
        // ============================================================
        decimal remain = detail.DebtSum - detail.PaidSum;
        if (remain <= 0)
        {
            // Долг полностью погашен - закрываем НПТ
            npt.InternalStatus = NptInternalStatus.ClosedExternally;
            await _nptRepo.UpdateAsync(npt);
            return;
        }

        // ============================================================
        // Шаг 6: Расчет комиссии и суммы к оплате
        // ============================================================
        decimal fee = _commission.Calculate(remain);  // Расчет комиссии
        decimal amountToPay;

        if (account.Balance >= remain + fee)
        {
            // Сценарий A: Баланс покрывает весь долг + комиссию
            // Платим полную сумму долга
            amountToPay = remain;
        }
        else if (account.Balance > fee)
        {
            // Сценарий B: Не хватает на весь долг, но хватает на комиссию
            // Платим частично (максимально возможную сумму)
            amountToPay = account.Balance - fee;
        }
        else
        {
            // Сценарий C: Баланс не покрывает даже комиссию
            // Ждем пополнения счета
            npt.InternalStatus = NptInternalStatus.WaitingFunds;
            await _nptRepo.UpdateAsync(npt);
            _logger.LogInformation("НПТ {Num}: баланс {Bal} недостаточен даже для комиссии {Fee}", 
                npt.Number, account.Balance, fee);
            return;
        }

        // ============================================================
        // Шаг 7: Атомарное списание средств (транзакция БД)
        // ============================================================
        await using var dbTx = await _db.Database.BeginTransactionAsync();
        try
        {
            // Обновляем баланс счета (списываем сумму + комиссию)
            account.Balance -= amountToPay + fee;
            _db.Accounts.Update(account);

            // Создаем записи транзакций:
            // 1. Комиссия (списание на транзитный счет)
            // 2. Налоговый платеж (перевод в ГНС)
            await _db.BankTransactions.AddRangeAsync(
                new BankTransaction 
                { 
                    NptBankId = npt.Id, 
                    AccountId = account.Id, 
                    Amount = fee,        
                    FromAccount = account.Id.ToString(), 
                    ToAccount = "TRANSIT", 
                    Type = "Commission",  
                    CreatedAt = DateTime.UtcNow 
                },
                new BankTransaction 
                { 
                    NptBankId = npt.Id, 
                    AccountId = account.Id, 
                    Amount = amountToPay, 
                    FromAccount = account.Id.ToString(), 
                    ToAccount = "GNS",     
                    Type = "TaxPayment", 
                    CreatedAt = DateTime.UtcNow 
                }
            );
            
            await _db.SaveChangesAsync();  // Сохраняем изменения
            await dbTx.CommitAsync();      // Подтверждаем транзакцию
        }
        catch (Exception ex)
        {
            // Откатываем транзакцию при ошибке
            await dbTx.RollbackAsync();
            _logger.LogError(ex, "Ошибка списания для {Num}", npt.Number);
            throw;
        }

        // ============================================================
        // Шаг 8: Подтверждение платежа в ГНС
        // ============================================================
        var result = await _gnsApi.SendPaymentAsync(npt.Number, amountToPay);

        if (result == null)
        {
            // ГНС не ответила - переводим в статус ожидания подтверждения
            npt.InternalStatus = NptInternalStatus.WaitingGnsConfirmation;
            npt.RetryCount = 0;
            npt.LastRetryAt = null;
            await _nptRepo.UpdateAsync(npt);
            _logger.LogWarning("ГНС не ответила для {Num} — WaitingGnsConfirmation", npt.Number);
            return;
        }

        // ============================================================
        // Шаг 9: Обработка результата платежа
        // ============================================================
        if (result.Success)
        {
            if (result.NewStatus == 3)  // Статус 3 = полностью оплачен
            {
                // Полная оплата
                npt.InternalStatus = NptInternalStatus.Paid;
                await _nptRepo.UpdateAsync(npt);

                // Отправляем чек в Telegram
                await _telegram.SendReceiptAsync(new ReceiptDto(
                    npt.Number, 
                    client.Tin, 
                    client.FullName, 
                    amountToPay, 
                    fee, 
                    amountToPay + fee, 
                    DateTime.UtcNow
                ));
                _logger.LogInformation("НПТ {Num} ОПЛАЧЕН ПОЛНОСТЬЮ", npt.Number);
            }
            else
            {
                // Частичная оплата принята ГНС (статус 4)
                // НПТ возвращается в очередь WaitingFunds, чтобы при следующем пополнении
                // баланса Worker доплатил остаток автоматически.
                npt.InternalStatus = NptInternalStatus.WaitingFunds;
                await _nptRepo.UpdateAsync(npt);
                _logger.LogInformation("НПТ {Num}: частичная оплата {Sum} принята, ждём остаток", 
                    npt.Number, amountToPay);
            }
        }
        else
        {
            // ============================================================
            // ОШИБКА: ГНС отвергла платеж - компенсация средств
            // ============================================================
            _logger.LogWarning("ГНС отвергла платёж {Num}: {Err}", npt.Number, result.Error);

            // Возвращаем списанные средства на счет
            await using var compTx = await _db.Database.BeginTransactionAsync();
            try
            {
                // Восстанавливаем баланс
                account.Balance += amountToPay + fee;
                _db.Accounts.Update(account);

                // Отмечаем все транзакции банка как отмененные (reverse)
                await _txRepo.MarkReversedByNptBankIdAsync(npt.Id);

                // Закрываем НПТ как невалидный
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

    // ============================================================
    // МЕТОД ПОВТОРНОЙ ПОПЫТКИ ПОДТВЕРЖДЕНИЯ
    // ============================================================

    /// <summary>
    /// Повторяет попытку подтверждения платежа для банка НПТ.
    /// Используется для ручного или автоматического повтора после неудачной отправки.
    /// </summary>
    /// <param name="npt">Объект банка НПТ</param>
    /// <remarks>
    /// Лимит попыток: не более 3-х.
    /// После 3-х неудачных попыток обработка прекращается.
    /// </remarks>
    public async Task RetryConfirmationAsync(NptBank npt)
    {
        // Проверка лимита попыток
        if (npt.RetryCount >= 3) 
        { 
            _logger.LogError("Исчерпаны ретраи для {Num}", npt.Number); 
            return; 
        }

        // Увеличиваем счетчик попыток и обновляем время
        npt.RetryCount++;
        npt.LastRetryAt = DateTime.UtcNow;
        await _nptRepo.UpdateAsync(npt);

        // Получаем актуальный статус из ГНС
        GnsNptDetailDto? detail;
        try 
        { 
            detail = await _gnsApi.GetNptDetailAsync(npt.Number); 
        }
        catch 
        { 
            return;  // ГНС недоступна - выходим
        }

        // Проверка: если банк закрыт или долг погашен
        if (detail == null || detail.Status == 3 || detail.DebtSum - detail.PaidSum <= 0)
        {
            npt.InternalStatus = NptInternalStatus.ClosedExternally;
            await _nptRepo.UpdateAsync(npt);
            return;
        }

        // Расчет остатка и повторная отправка платежа
        decimal remain = detail.DebtSum - detail.PaidSum;
        var result = await _gnsApi.SendPaymentAsync(npt.Number, remain);
        
        if (result == null) 
            return;  // ГНС не ответила

        if (result.Success)
        {
            // Платеж успешно отправлен
            var client = await _clientRepo.FindByTinAsync(npt.Tin);
            decimal fee = _commission.Calculate(remain);

            if (result.NewStatus == 3)  // Полностью оплачен
            {
                npt.InternalStatus = NptInternalStatus.Paid;
                await _nptRepo.UpdateAsync(npt);

                // Отправляем чек
                await _telegram.SendReceiptAsync(new ReceiptDto(
                    npt.Number, 
                    client?.Tin ?? npt.Tin, 
                    client?.FullName ?? "-", 
                    remain, 
                    fee, 
                    remain + fee, 
                    DateTime.UtcNow
                ));
            }
            else  // Частично оплачен
            {
                npt.InternalStatus = NptInternalStatus.WaitingFunds;
                await _nptRepo.UpdateAsync(npt);
            }
        }
        else
        {
            // Платеж отклонен - закрываем НПТ
            npt.InternalStatus = NptInternalStatus.ClosedExternally;
            await _nptRepo.UpdateAsync(npt);
        }
    }
}