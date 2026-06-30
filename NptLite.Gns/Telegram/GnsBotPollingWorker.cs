using System.Text;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using NptLite.Gns.Repositories;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;

namespace NptLite.Gns.Telegram;

public class GnsBotPollingWorker : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<GnsBotPollingWorker> _logger;
    private readonly TelegramBotClient? _botClient;
    private readonly bool _enabled;

    public GnsBotPollingWorker(IConfiguration config, IServiceProvider services, ILogger<GnsBotPollingWorker> logger)
    {
        _services = services;
        _logger = logger;
        var token = config["Telegram:GnsBotToken"];
        _enabled = !string.IsNullOrEmpty(token) && token != "PLACEHOLDER";
        if (_enabled)
            _botClient = new TelegramBotClient(token!);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_enabled)
        {
            _logger.LogWarning("GnsBotPollingWorker отключён (токен не задан)");
            return;
        }

        _botClient!.StartReceiving(
            OnUpdate,
            OnError,
            new ReceiverOptions { AllowedUpdates = new[] { UpdateType.Message } },
            stoppingToken);

        _logger.LogInformation("Бот ГНС: long polling запущен");
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private async Task OnUpdate(ITelegramBotClient client, Update update, CancellationToken ct)
    {
        if (update.Message?.Text is not { } text)
            return;
            var chatId = update.Message.Chat.Id;

            using var scope = _services.CreateScope();
            var repo = scope.ServiceProvider.GetRequiredService<INptRepository>();

            if (text.StartsWith("/stats"))
            {
                var all = await repo.GetAllAsync();
                var msg = $"Сводка:\nВсего: {all.Count}\nВыставлено: {all.Count(x => x.Status == 2)}\nИсполнено: {all.Count(x => x.Status == 3)}";
                await client.SendMessage(chatId, msg, cancellationToken: ct);
            }
            else if (text.StartsWith("/pending"))
            {
                var pending = await repo.GetByStatusesAsync(new[] { 2, 4 });
                if (!pending.Any())
                {
                    await client.SendMessage(chatId, "Нет pending НПТ", cancellationToken: ct);
                    return;
                }
                var sb = new StringBuilder("Список pending:\n");
                foreach (var n in pending)
                    sb.AppendLine($"{n.Number} | {n.Taxpayer.Tin} | {n.DebtSum:F2} KGS");
                await client.SendMessage(chatId, sb.ToString(), cancellationToken: ct);
            }
    }

    private Task OnError(ITelegramBotClient client, Exception ex, CancellationToken ct)
    {
        _logger.LogError(ex, "Ошибка бота ГНС");
        return Task.CompletedTask;
    }
}
