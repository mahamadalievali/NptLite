using NptLite.Gns.Exceptions;
using NptLite.Gns.Models;
using NptLite.Gns.Repositories;
using NptLite.Gns.Telegram;
using NptLite.Shared.Dtos;

namespace NptLite.Gns.Services;

public class NptService : INptService
{
    private readonly INptRepository _nptRepo;
    private readonly ITaxpayerRepository _taxpayerRepo;
    private readonly IGnsTelegramService _telegram;
    private readonly ILogger<NptService> _logger;

    public NptService(
        INptRepository nptRepo,
        ITaxpayerRepository taxpayerRepo,
        IGnsTelegramService telegram,
        ILogger<NptService> logger)
    {
        _nptRepo = nptRepo;
        _taxpayerRepo = taxpayerRepo;
        _telegram = telegram;
        _logger = logger;
    }

    public async Task<List<NptResponseDto>> GetUnansweredAsync()
    {
        var entities = await _nptRepo.GetByStatusesAsync(new[] { 2, 4 });
        return entities.Select(e => new NptResponseDto(
            e.Number,
            e.Taxpayer.Tin,
            e.Taxpayer.FullName,
            e.DebtSum,
            e.Status,
            e.CreatedAt
        )).ToList();
    }

    public async Task<NptDetailDto?> GetDetailAsync(string number)
    {
        var entity = await _nptRepo.FindByNumberAsync(number);
        if (entity == null) return null;

        _ = Task.Run(async () =>
        {
            try { await _telegram.SendNptAcceptedAsync(entity.Number, entity.Taxpayer.Tin, entity.DebtSum); }
            catch (Exception ex) { _logger.LogWarning(ex, "Ошибка отправки в Telegram"); }
        });

        return new NptDetailDto(
            entity.Number,
            entity.Taxpayer.Tin,
            entity.DebtSum,
            entity.PaidSum,
            entity.Status
        );
    }

    public async Task<PaymentResultDto> ApplyPaymentAsync(PaymentRequestDto dto)
    {
        var entity = await _nptRepo.FindByNumberAsync(dto.NptNumber)
            ?? throw new NptNotFoundException($"НПТ {dto.NptNumber} не найден");

        if (entity.Status == 3)
            throw new AlreadyPaidException($"НПТ {dto.NptNumber} уже исполнен");

        entity.PaidSum += dto.Sum;
        entity.Status = entity.PaidSum >= entity.DebtSum ? 3 : 4;

        await _nptRepo.UpdateAsync(entity);

        _ = Task.Run(async () =>
        {
            try { await _telegram.SendNptPaidAsync(entity.Number, dto.Sum, entity.Status); }
            catch (Exception ex) { _logger.LogWarning(ex, "Ошибка отправки в Telegram"); }
        });

        return new PaymentResultDto(true, entity.Status, null);
    }

    public async Task<NptEntity> CreateAsync(CreateNptRequestDto dto)
    {
        var taxpayer = await _taxpayerRepo.FindByTinAsync(dto.Tin);
        if (taxpayer == null)
        {
            taxpayer = await _taxpayerRepo.AddAsync(new Taxpayer
            {
                Tin = dto.Tin,
                FullName = dto.FullName
            });
        }

        int seq = await _nptRepo.GetNextSequenceAsync();
        string number = $"NPT-{DateTime.UtcNow.Year}-{seq:D6}";

        var entity = new NptEntity
        {
            Number = number,
            TaxpayerId = taxpayer.Id,
            DebtSum = dto.DebtSum,
            PaidSum = 0m,
            Status = 2,
            CreatedAt = DateTime.UtcNow
        };

        return await _nptRepo.AddAsync(entity);
    }

    public async Task<List<NptEntity>> GetAllAsync()
    {
        return await _nptRepo.GetAllAsync();
    }
}
