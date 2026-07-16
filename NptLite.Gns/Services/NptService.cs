using System.Collections.Concurrent;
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

    // Тротлинг уведомлений "Принят к оплате": без этого банк, проверяя статус
    // перед каждой попыткой оплаты (в т.ч. пока не хватает денег и он спрашивает
    // каждые ~10 сек), заспамит Telegram ГНС одинаковыми сообщениями.
    private static readonly ConcurrentDictionary<string, DateTime> _lastAcceptedNotify = new();
    private static readonly TimeSpan _acceptedNotifyCooldown = TimeSpan.FromMinutes(5);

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

        var now = DateTime.UtcNow;
        if (!_lastAcceptedNotify.TryGetValue(number, out var last) || now - last >= _acceptedNotifyCooldown)
        {
            _lastAcceptedNotify[number] = now;
            _ = Task.Run(async () =>
            {
                try { await _telegram.SendNptAcceptedAsync(entity.Number, entity.Taxpayer.Tin, entity.DebtSum); }
                catch (Exception ex) { _logger.LogWarning(ex, "Ошибка отправки в Telegram"); }
            });
        }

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
            try { await _telegram.SendNptPaidAsync(entity.Number, dto.Sum, entity.PaidSum, entity.DebtSum, entity.Status); }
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

        // Раньше номер генерировался как COUNT(*)+1 — коллизии при удалении записей
        // и при параллельных запросах. Теперь — случайные 6 цифр + проверка уникальности.
        string number;
        var rnd = new Random();
        do
        {
            number = $"NPT-{DateTime.UtcNow.Year}-{rnd.Next(0, 1_000_000):D6}";
        }
        while (await _nptRepo.FindByNumberAsync(number) != null);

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