using System.Text;
using QRCoder;
using Telegram.Bot;
using Telegram.Bot.Types;
using NptLite.Shared.Dtos;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace NptLite.Bank.Telegram;

public class BankTelegramService : IBankTelegramService
{
    private readonly TelegramBotClient? _bot;
    private readonly long _chatId;
    private readonly bool _enabled;
    private readonly ILogger<BankTelegramService> _logger;

    public BankTelegramService(IConfiguration config, ILogger<BankTelegramService> logger)
    {
        _logger = logger;
        var token = config["Telegram:BankBotToken"];
        var chatIdStr = config["Telegram:BankChatId"];
        _enabled = !string.IsNullOrEmpty(token) && token != "PLACEHOLDER"
        && long.TryParse(chatIdStr, out long chatId) && chatId != 0;
        if (_enabled)
        {
            _chatId = long.Parse(chatIdStr!);
            _bot = new TelegramBotClient(token!);
        }
        else
        {
            _logger.LogWarning("Telegram Bank бот не настроен — чеки отключены");
        }
    }

    public async Task SendReceiptAsync(ReceiptDto r)
    {
        var text = new StringBuilder()
        .AppendLine("✅ ОПЛАЧЕНО")
        .AppendLine($"НПТ: {r.NptNumber}")
        .AppendLine($"Клиент: {r.ClientFullName}")
        .AppendLine($"ИНН: {MaskTin(r.Tin)}")
        .AppendLine($"Долг: {r.DebtSum:F2} KGS")
        .AppendLine($"Комиссия: {r.Commission:F2} KGS")
        .AppendLine($"Итого: {r.TotalDebited:F2} KGS")
        .AppendLine($"Дата: {r.PaidAt:yyyy-MM-dd HH:mm:ss} UTC")
        .ToString();

        if (!_enabled)
        {
            _logger.LogInformation("Чек (без Telegram):\n{Text}", text);
            return;
        }

        try
        {
            var qrData = $"{{\"npt\":\"{r.NptNumber}\",\"tin\":\"{r.Tin}\",\"sum\":{r.DebtSum},\"date\":\"{r.PaidAt:O}\"}}";
            using var qrStream = GenerateQrPng(qrData);
            // Используем InputFileStream вместо устаревшего InputOnlineFile
            // SendPhoto (без Async) — актуальный метод в Telegram.Bot 20.x,
            // SendPhotoAsync помечен Obsolete
            await _bot!.SendPhoto(_chatId, new InputFileStream(qrStream, "receipt.png"), caption: text);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка отправки чека в Telegram");
        }
    }

    public async Task SendErrorAsync(string message)
    {
        if (!_enabled)
        {
            _logger.LogWarning("Ошибка банка: {Msg}", message);
            return;
        }
        try
        {
            // Используем SendMessage вместо устаревшего SendTextMessageAsync
            await _bot!.SendMessage(_chatId, $"❌ {message}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка SendError в Telegram");
        }
    }

    private static string MaskTin(string tin)
    {
        if (tin.Length < 14) return tin;
        return tin[..6] + "******" + tin[^2..];
    }

    private static MemoryStream GenerateQrPng(string text)
    {
        using var gen = new QRCodeGenerator();
        var data = gen.CreateQrCode(text, QRCodeGenerator.ECCLevel.Q);
        var qr = new PngByteQRCode(data);
        var bytes = qr.GetGraphic(10);
        return new MemoryStream(bytes);
    }
}
