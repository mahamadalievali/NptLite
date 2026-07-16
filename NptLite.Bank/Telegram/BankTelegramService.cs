using System.Text;
using QRCoder;
using Telegram.Bot;
using Telegram.Bot.Types;
using NptLite.Shared.Dtos;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace NptLite.Bank.Telegram;

/// <summary>
/// Сервис для отправки уведомлений и чеков в Telegram.
/// Использует Telegram Bot API для отправки сообщений и изображений.
/// </summary>
/// <remarks>
/// Основные функции:
/// - Отправка чеков об оплате (с QR-кодом)
/// - Отправка уведомлений об ошибках
/// - Автоматическое маскирование ИНН для безопасности
/// </remarks>
public class BankTelegramService : IBankTelegramService
{
    // ============================================================
    // ПОЛЯ И ЗАВИСИМОСТИ
    // ============================================================
    
    /// <summary>Клиент Telegram Bot API</summary>
    private readonly TelegramBotClient? _bot;
    
    /// <summary>ID чата для отправки сообщений</summary>
    private readonly long _chatId;
    
    /// <summary>Флаг: включен ли Telegram бот</summary>
    private readonly bool _enabled;
    
    /// <summary>Логгер для записи событий</summary>
    private readonly ILogger<BankTelegramService> _logger;

    /// <summary>
    /// Конструктор сервиса. Инициализирует Telegram бота из конфигурации.
    /// </summary>
    /// <param name="config">Конфигурация приложения (токен бота, ID чата)</param>
    /// <param name="logger">Логгер для записи событий</param>
    /// <remarks>
    /// Если токен не задан или равен "PLACEHOLDER", бот считается выключенным.
    /// Это позволяет безопасно запускать приложение без настройки Telegram.
    /// </remarks>
    public BankTelegramService(IConfiguration config, ILogger<BankTelegramService> logger)
    {
        _logger = logger;
        
        // Получаем настройки из конфигурации
        var token = config["Telegram:BankBotToken"];
        var chatIdStr = config["Telegram:BankChatId"];
        
        // Проверяем, что токен задан и не является заглушкой
        _enabled = !string.IsNullOrEmpty(token) && token != "PLACEHOLDER"
            && long.TryParse(chatIdStr, out long chatId) && chatId != 0;
            
        if (_enabled)
        {
            // Инициализируем клиент Telegram Bot
            _chatId = long.Parse(chatIdStr!);
            _bot = new TelegramBotClient(token!);
            _logger.LogInformation("Telegram Bank бот успешно инициализирован");
        }
        else
        {
            // Логируем предупреждение, если бот не настроен
            _logger.LogWarning("Telegram Bank бот не настроен — чеки отключены");
        }
    }

    // ============================================================
    // ОТПРАВКА ЧЕКА ОБ ОПЛАТЕ
    // ============================================================

    /// <summary>
    /// Отправляет чек об оплате в Telegram с QR-кодом.
    /// </summary>
    /// <param name="r">DTO с данными чека (номер НПТ, сумма, комиссия и т.д.)</param>
    /// <remarks>
    /// Формирует текстовый чек, генерирует QR-код с данными платежа
    /// и отправляет их как фото с подписью.
    /// Если бот отключен - только логирует чек.
    /// </remarks>
    public async Task SendReceiptAsync(ReceiptDto r)
    {
        // ============================================================
        // Шаг 1: Формирование текста чека
        // ============================================================
        var text = new StringBuilder()
            .AppendLine("✅ ОПЛАЧЕНО")                                    // Заголовок
            .AppendLine($"НПТ: {r.NptNumber}")                           // Номер НПТ
            .AppendLine($"Клиент: {r.ClientFullName}")                  // ФИО клиента
            .AppendLine($"ИНН: {MaskTin(r.Tin)}")                       // Маскированный ИНН
            .AppendLine($"Долг: {r.DebtSum:F2} KGS")                    // Сумма долга
            .AppendLine($"Комиссия: {r.Commission:F2} KGS")             // Комиссия
            .AppendLine($"Итого: {r.TotalDebited:F2} KGS")              // Общая сумма
            .AppendLine($"Дата: {r.PaidAt:yyyy-MM-dd HH:mm:ss} UTC")   // Дата и время
            .ToString();

        // Если бот отключен - просто логируем чек
        if (!_enabled)
        {
            _logger.LogInformation("Чек (без Telegram):\n{Text}", text);
            return;
        }

        try
        {
            // ============================================================
            // Шаг 2: Генерация QR-кода с данными платежа
            // ============================================================
            var qrData = $"{{\"npt\":\"{r.NptNumber}\",\"tin\":\"{r.Tin}\",\"sum\":{r.DebtSum},\"date\":\"{r.PaidAt:O}\"}}";
            
            using var qrStream = GenerateQrPng(qrData);
            
            // ============================================================
            // Шаг 3: Отправка фото с чеком
            // ============================================================
            // Используем InputFileStream вместо устаревшего InputOnlineFile
            // SendPhoto (без Async) — актуальный метод в Telegram.Bot 20.x,
            // SendPhotoAsync помечен Obsolete
            await _bot!.SendPhoto(
                _chatId,                                    // ID чата
                new InputFileStream(qrStream, "receipt.png"), // Фото с QR-кодом
                caption: text                               // Подпись к фото (текст чека)
            );
            
            _logger.LogInformation("Чек для НПТ {NptNumber} отправлен в Telegram", r.NptNumber);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка отправки чека в Telegram");
        }
    }

    // ============================================================
    // ОТПРАВКА УВЕДОМЛЕНИЯ ОБ ОШИБКЕ
    // ============================================================

    /// <summary>
    /// Отправляет уведомление об ошибке в Telegram.
    /// </summary>
    /// <param name="message">Текст сообщения об ошибке</param>
    /// <remarks>
    /// Если бот отключен - только логирует сообщение.
    /// Сообщение отправляется с префиксом ❌ для наглядности.
    /// </remarks>
    public async Task SendErrorAsync(string message)
    {
        // Если бот отключен - просто логируем
        if (!_enabled)
        {
            _logger.LogWarning("Ошибка банка: {Msg}", message);
            return;
        }

        try
        {
            // Используем SendMessage вместо устаревшего SendTextMessageAsync
            await _bot!.SendMessage(_chatId, $"❌ {message}");
            _logger.LogInformation("Уведомление об ошибке отправлено в Telegram");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка SendError в Telegram");
        }
    }

    // ============================================================
    // ВСПОМОГАТЕЛЬНЫЕ МЕТОДЫ
    // ============================================================

    /// <summary>
    /// Маскирует ИНН для безопасности (показывает только первые 6 и последние 2 символа).
    /// </summary>
    /// <param name="tin">ИНН клиента</param>
    /// <returns>Маскированный ИНН</returns>
    /// <remarks>
    /// Пример: "12345678901234" → "123456******34"
    /// Если длина ИНН меньше 14 символов, возвращается без изменений.
    /// </remarks>
    private static string MaskTin(string tin)
    {
        if (tin.Length < 14) 
            return tin;
            
        // Берем первые 6 символов, добавляем 6 звездочек и последние 2 символа
        return tin[..6] + "******" + tin[^2..];
    }

    /// <summary>
    /// Генерирует QR-код в формате PNG из текстовых данных.
    /// </summary>
    /// <param name="text">Текст для кодирования в QR-код</param>
    /// <returns>Поток MemoryStream с PNG-изображением QR-кода</returns>
    /// <remarks>
    /// Использует библиотеку QRCoder для генерации QR-кода.
    /// Уровень коррекции ошибок: Q (до 25% повреждений).
    /// Размер пикселя: 10 (хорошо читается на экране).
    /// </remarks>
    private static MemoryStream GenerateQrPng(string text)
    {
        // Создаем генератор QR-кодов
        using var gen = new QRCodeGenerator();
        
        // Создаем данные QR-кода с уровнем коррекции Q
        var data = gen.CreateQrCode(text, QRCodeGenerator.ECCLevel.Q);
        
        // Создаем PNG-генератор для QR-кода
        var qr = new PngByteQRCode(data);
        
        // Генерируем PNG с размером пикселя 10
        var bytes = qr.GetGraphic(10);
        
        // Возвращаем MemoryStream с изображением
        return new MemoryStream(bytes);
    }
}