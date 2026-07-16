using NptLite.Bank.Repositories;
using NptLite.Bank.Services;
using NptLite.Bank.Telegram;

namespace NptLite.Bank.Workers;

public class ProcessingWorker : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<ProcessingWorker> _logger;
    private readonly int _intervalSec;
    private readonly int _batchSize;
    private readonly int _retryDelayMin;

    public ProcessingWorker(IServiceProvider services, IConfiguration config, ILogger<ProcessingWorker> logger)
    {
        _services = services;
        _logger = logger;
        _intervalSec   = config.GetValue<int>("Workers:ProcessingIntervalSeconds", 10);
        _batchSize      = config.GetValue<int>("Workers:BatchSize", 20);
        _retryDelayMin  = config.GetValue<int>("Workers:RetryConfirmationDelayMinutes", 1);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ProcessingWorker запущен (интервал {Sec}с)", _intervalSec);

        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromSeconds(_intervalSec), stoppingToken);

            try
            {
                using var scope    = _services.CreateScope();
                var repo           = scope.ServiceProvider.GetRequiredService<INptBankRepository>();
                var paymentService = scope.ServiceProvider.GetRequiredService<IPaymentService>();
                var telegram       = scope.ServiceProvider.GetRequiredService<IBankTelegramService>();

                // Основная очередь: New | WaitingFunds
                var batch = await repo.GetPendingAsync(_batchSize);
                if (batch.Count > 0)
                    _logger.LogInformation("ProcessingWorker: обрабатываем {Count} НПТ", batch.Count);

                foreach (var npt in batch)
                {
                    try { await paymentService.ProcessNptAsync(npt); }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Ошибка обработки НПТ {Num}", npt.Number);
                        await telegram.SendErrorAsync($"Ошибка обработки {npt.Number}: {ex.Message}");
                    }
                }

                // Повторные подтверждения: WaitingGnsConfirmation
                var waiting = await repo.GetWaitingConfirmationAsync();
                foreach (var npt in waiting)
                {
                    if (npt.LastRetryAt.HasValue &&
                        (DateTime.UtcNow - npt.LastRetryAt.Value).TotalMinutes < _retryDelayMin)
                        continue;

                    try { await paymentService.RetryConfirmationAsync(npt); }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Ошибка ретрая для {Num}", npt.Number);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Критическая ошибка ProcessingWorker");
                try
                {
                    using var errScope = _services.CreateScope();
                    var telegram = errScope.ServiceProvider.GetRequiredService<IBankTelegramService>();
                    await telegram.SendErrorAsync($"Воркер упал: {ex.Message}");
                }
                catch (Exception notifyEx)
                {
                    _logger.LogError(notifyEx, "Не удалось отправить уведомление о падении воркера");
                }
            }
        }
    }
}
