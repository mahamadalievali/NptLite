using Telegram.Bot;

namespace NptLite.Gns.Telegram;

public class GnsTelegramService : IGnsTelegramService
{
    private readonly TelegramBotClient _botClient;
    private readonly long _chatId;
    private readonly ILogger<GnsTelegramService> _logger;
    private readonly bool _enabled;

    public GnsTelegramService(IConfiguration config, ILogger<GnsTelegramService> logger)
    {
        _logger = logger;
        var token = config["Telegram:GnsBotToken"];
        var chatIdStr = config["Telegram:GnsChatId"];

        _enabled = !string.IsNullOrEmpty(token) && token != "PLACEHOLDER"
        && long.TryParse(chatIdStr, out long chatId) && chatId != 0;

        if (_enabled)
        {
            _chatId = long.Parse(chatIdStr!);
            _botClient = new TelegramBotClient(token!);
        }
        else
        {
            _logger.LogWarning("Telegram GNS бот не настроен — уведомления отключены");
            _botClient = null!;
        }
    }

    public async Task SendNptAcceptedAsync(string number, string tin, decimal debtSum)
    {
        await SendMessageAsync($"Принят к оплате: {number}, ИНН: {MaskTin(tin)}, сумма: {debtSum:F2} KGS");
    }

    public async Task SendNptPaidAsync(string number, decimal sum, int newStatus)
    {
        var statusText = newStatus == 3 ? "Исполнено" : "Частично";
        await SendMessageAsync($"Оплата: {number} — {sum:F2} KGS. Статус: {statusText}");
    }

    public async Task SendMessageAsync(string message)
    {
        if (!_enabled) { _logger.LogDebug("Telegram (GNS): {Message}", message); return; }
        try
        {
            // Используем SendMessage вместо SendTextMessageAsync
            await _botClient.SendMessage(_chatId, message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка Telegram GNS");
        }
    }

    private static string MaskTin(string tin)
    {
        if (tin.Length < 14) return tin;
        return tin[..6] + "******" + tin[^2..];
    }
}
