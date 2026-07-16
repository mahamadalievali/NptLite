using NptLite.Bank.Models;
using NptLite.Bank.Repositories;
using NptLite.Bank.Services;

namespace NptLite.Bank.Workers;

public class IngestionWorker : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<IngestionWorker> _logger;
    private readonly int _intervalSec;

    public IngestionWorker(IServiceProvider services, IConfiguration config, ILogger<IngestionWorker> logger)
    {
        _services = services;
        _logger = logger;
        _intervalSec = config.GetValue<int>("Workers:IngestionIntervalSeconds", 30);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("IngestionWorker запущен (интервал {Sec}с)", _intervalSec);

        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromSeconds(_intervalSec), stoppingToken);

            try
            {
                using var scope = _services.CreateScope();
                var gnsApi = scope.ServiceProvider.GetRequiredService<IGnsApiClient>();
                var repo   = scope.ServiceProvider.GetRequiredService<INptBankRepository>();

                var list = await gnsApi.GetUnansweredAsync();
                _logger.LogInformation("IngestionWorker: получено {Count} НПТ от ГНС", list.Count);

                foreach (var dto in list)
                {
                    var existing = await repo.FindByNumberAsync(dto.Number);
                    if (existing == null)
                    {
                        await repo.CreateAsync(new NptBank
                        {
                            Number = dto.Number,
                            Tin = dto.Tin,
                            DebtSum = dto.DebtSum,
                            GnsStatus = dto.Status,
                            InternalStatus = NptInternalStatus.New,
                            UpdatedAt = DateTime.UtcNow
                        });
                        _logger.LogDebug("Добавлен НПТ {Num}", dto.Number);
                    }
                    else
                    {
                        existing.DebtSum = dto.DebtSum;
                        existing.GnsStatus = dto.Status;
                        // Если НПТ ещё не оплачен (статус 2 или 4), возвращаем его в очередь обработки
                        if (dto.Status == 2 || dto.Status == 4)
                        {
                            existing.InternalStatus = NptInternalStatus.New;
                        }
                        else if (dto.Status == 3)
                        {
                            existing.InternalStatus = NptInternalStatus.ClosedExternally;
                        }
                        await repo.UpdateAsync(existing);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "IngestionWorker: ГНС недоступна");
            }
        }
    }
}
