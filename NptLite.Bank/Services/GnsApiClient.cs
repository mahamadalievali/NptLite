using System.Net.Http.Json;
using Polly;
using Polly.Retry;
using NptLite.Shared.Dtos;

namespace NptLite.Bank.Services;

/// <summary>
/// Клиент для взаимодействия с API ГНС (Государственной Налоговой Службы).
/// Отвечает за отправку запросов к внешней системе ГНС и обработку ответов.
/// </summary>
/// <remarks>
/// Использует библиотеку Polly для реализации политик повторных попыток (retry).
/// Важно: ретраи применяются ТОЛЬКО для GET-запросов (безопасные операции).
/// POST-запросы (изменяющие данные) НЕ ретраятся автоматически во избежание дублирования платежей.
/// </remarks>
public class GnsApiClient : IGnsApiClient
{
    // HTTP-клиент для выполнения запросов к API ГНС
    private readonly HttpClient _http;
    
    // Логгер для записи ошибок и предупреждений
    private readonly ILogger<GnsApiClient> _logger;
    
    // Политика повторных попыток для GET-запросов
    private readonly AsyncRetryPolicy _getRetryPolicy;

    /// <summary>
    /// Конструктор клиента. Получает зависимости через Dependency Injection.
    /// </summary>
    /// <param name="http">HTTP-клиент с настроенным базовым адресом ГНС</param>
    /// <param name="logger">Логгер для записи событий</param>
    public GnsApiClient(HttpClient http, ILogger<GnsApiClient> logger)
    {
        _http = http;
        _logger = logger;

        // ============================================================
        // НАСТРОЙКА ПОЛИТИКИ ПОВТОРНЫХ ПОПЫТОК (RETRY POLICY)
        // ============================================================
        // Ретраи только для GET-запросов. POST /payment НИКОГДА не ретраится
        // автоматически — иначе есть риск задвоить подтверждение уже списанного
        // платежа. Повтор подтверждения делается только вручную через
        // PaymentService.RetryConfirmationAsync.
        // ============================================================
        _getRetryPolicy = Policy
            // Обрабатываем ошибки соединения и таймауты
            .Handle<HttpRequestException>()
            .Or<TaskCanceledException>()
            // Пытаемся повторить до 3 раз с задержкой 5 секунд между попытками
            .WaitAndRetryAsync(3, _ => TimeSpan.FromSeconds(5));
    }

    /// <summary>
    /// Получает список банков НПТ, ожидающих ответа от ГНС.
    /// </summary>
    /// <returns>
    /// Список объектов GnsNptDto с данными банков.
    /// В случае ошибки возвращает пустой список.
    /// </returns>
    /// <remarks>
    /// GET-запрос, поэтому использует политику повторных попыток.
    /// При ошибке будет выполнено до 3 повторных попыток с интервалом 5 секунд.
    /// </remarks>
    public async Task<List<GnsNptDto>> GetUnansweredAsync()
    {
        return await _getRetryPolicy.ExecuteAsync(async () =>
        {
            // Выполняем GET-запрос к эндпоинту получения ожидающих банков
            var response = await _http.GetAsync("api/npt/unanswered");
            
            // Проверяем, что статус ответа успешный (2xx)
            response.EnsureSuccessStatusCode();
            
            // Десериализуем JSON-ответ в список DTO
            return await response.Content.ReadFromJsonAsync<List<GnsNptDto>>() ?? new();
        });
    }

    /// <summary>
    /// Получает детальную информацию о банке НПТ по его регистрационному номеру.
    /// </summary>
    /// <param name="number">Регистрационный номер банка</param>
    /// <returns>
    /// Объект GnsNptDetailDto с детальной информацией о банке,
    /// или null, если банк не найден (404).
    /// </returns>
    /// <remarks>
    /// GET-запрос с политикой повторных попыток.
    /// 404 (Not Found) обрабатывается отдельно и не вызывает исключение.
    /// Все остальные ошибки логируются и пробрасываются выше.
    /// </remarks>
    public async Task<GnsNptDetailDto?> GetNptDetailAsync(string number)
    {
        try
        {
            return await _getRetryPolicy.ExecuteAsync(async () =>
            {
                // Выполняем GET-запрос к эндпоинту получения деталей банка
                var response = await _http.GetAsync($"api/npt/{number}");
                
                // Если банк не найден, возвращаем null (не ошибка)
                if (response.StatusCode == System.Net.HttpStatusCode.NotFound) 
                    return null;
                
                // Проверяем успешность ответа для остальных статусов
                response.EnsureSuccessStatusCode();
                
                // Десериализуем JSON-ответ в DTO
                return await response.Content.ReadFromJsonAsync<GnsNptDetailDto>();
            });
        }
        catch (Exception ex)
        {
            // Логируем ошибку с контекстом (номер банка)
            _logger.LogError(ex, "GET /api/npt/{Number} failed", number);
            // Пробрасываем исключение выше
            throw;
        }
    }

    /// <summary>
    /// Отправляет платеж в ГНС для указанного банка НПТ.
    /// </summary>
    /// <param name="nptNumber">Регистрационный номер банка</param>
    /// <param name="sum">Сумма платежа</param>
    /// <returns>
    /// Объект GnsPaymentResultDto с результатом платежа,
    /// или null в случае ошибки.
    /// </returns>
    /// <remarks>
    /// POST-запрос, поэтому НЕ использует политику повторных попыток!
    /// Это критично для предотвращения дублирования платежей.
    /// 
    /// Возможные сценарии:
    /// - 200 OK: платеж успешно обработан
    /// - 400 BadRequest: ошибка валидации (возвращает детали ошибки)
    /// - Другие ошибки: логируются и возвращается null
    /// </remarks>
    public async Task<GnsPaymentResultDto?> SendPaymentAsync(string nptNumber, decimal sum)
    {
        try
        {
            // Отправляем POST-запрос с телом PaymentRequestDto (в формате JSON)
            // ВАЖНО: БЕЗ политики повторных попыток!
            var response = await _http.PostAsJsonAsync(
                "api/npt/payment", 
                new PaymentRequestDto(nptNumber, sum)
            );
            
            // Если статус ответа успешный (2xx)
            if (response.IsSuccessStatusCode)
                return await response.Content.ReadFromJsonAsync<GnsPaymentResultDto>();
            
            // Если ошибка валидации (400 BadRequest) - пытаемся получить детали
            if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
                return await response.Content.ReadFromJsonAsync<GnsPaymentResultDto>();

            // Другие ошибки (500, 503, 404 и т.д.) - логируем и возвращаем null
            _logger.LogError("POST /payment: {Code}", response.StatusCode);
            return null;
        }
        catch (Exception ex)
        {
            // Логируем ошибку с контекстом (номер банка)
            _logger.LogError(ex, "POST /payment failed for {Number}", nptNumber);
            return null;
        }
    }
}