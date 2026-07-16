using NptLite.Bank.Models;
using NptLite.Bank.Repositories;
using NptLite.Bank.Services;

namespace NptLite.Bank.Workers;

/// <summary>
/// Фоновый сервис (Worker) для загрузки данных о банках НПТ из ГНС.
/// Периодически опрашивает API ГНС и обновляет локальную базу данных.
/// </summary>
/// <remarks>
/// Основные задачи:
/// 1. Получение списка всех банков НПТ из ГНС
/// 2. Добавление новых банков в локальную БД
/// 3. Обновление статусов существующих банков
/// 4. Возврат банков в очередь обработки при изменении статуса
/// </remarks>
public class IngestionWorker : BackgroundService
{
    // ============================================================
    // ПОЛЯ И ЗАВИСИМОСТИ
    // ============================================================
    
    /// <summary>Провайдер сервисов для создания scope'ов (изолированных контейнеров DI)</summary>
    private readonly IServiceProvider _services;
    
    /// <summary>Логгер для записи событий</summary>
    private readonly ILogger<IngestionWorker> _logger;
    
    /// <summary>Интервал между опросами ГНС (в секундах)</summary>
    private readonly int _intervalSec;

    /// <summary>
    /// Конструктор воркера.
    /// </summary>
    /// <param name="services">Провайдер сервисов для получения зависимостей</param>
    /// <param name="config">Конфигурация приложения</param>
    /// <param name="logger">Логгер</param>
    /// <remarks>
    /// Интервал опроса настраивается в конфигурации:
    /// Workers:IngestionIntervalSeconds (по умолчанию 30 секунд)
    /// </remarks>
    public IngestionWorker(IServiceProvider services, IConfiguration config, ILogger<IngestionWorker> logger)
    {
        _services = services;
        _logger = logger;
        _intervalSec = config.GetValue<int>("Workers:IngestionIntervalSeconds", 30);
    }

    /// <summary>
    /// Основной метод выполнения воркера (запускается при старте приложения).
    /// </summary>
    /// <param name="stoppingToken">Токен отмены для graceful shutdown</param>
    /// <returns>Task (асинхронная операция)</returns>
    /// <remarks>
    /// Работает в бесконечном цикле с паузой между итерациями.
    /// При получении сигнала отмены корректно завершает работу.
    /// </remarks>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("IngestionWorker запущен (интервал {Sec}с)", _intervalSec);

        // Бесконечный цикл до получения сигнала отмены
        while (!stoppingToken.IsCancellationRequested)
        {
            // Ожидание с учетом токена отмены
            await Task.Delay(TimeSpan.FromSeconds(_intervalSec), stoppingToken);

            try
            {
                // ============================================================
                // Шаг 1: Создание scope для изолированного доступа к сервисам
                // ============================================================
                // Важно: BackgroundService использует Scoped сервисы,
                // поэтому создаем отдельный scope для каждой итерации
                using var scope = _services.CreateScope();
                
                // Получаем необходимые сервисы
                var gnsApi = scope.ServiceProvider.GetRequiredService<IGnsApiClient>();
                var repo   = scope.ServiceProvider.GetRequiredService<INptBankRepository>();

                // ============================================================
                // Шаг 2: Получение списка банков из ГНС
                // ============================================================
                var list = await gnsApi.GetUnansweredAsync();
                _logger.LogInformation("IngestionWorker: получено {Count} НПТ от ГНС", list.Count);

                // ============================================================
                // Шаг 3: Обработка каждого банка из списка
                // ============================================================
                foreach (var dto in list)
                {
                    // Проверяем, существует ли банк в локальной БД
                    var existing = await repo.FindByNumberAsync(dto.Number);
                    
                    if (existing == null)
                    {
                        // ============================================================
                        // Сценарий А: Новый банк - добавляем в БД
                        // ============================================================
                        await repo.CreateAsync(new NptBank
                        {
                            Number = dto.Number,                      // Регистрационный номер
                            Tin = dto.Tin,                            // ИНН банка
                            DebtSum = dto.DebtSum,                    // Сумма задолженности
                            GnsStatus = dto.Status,                   // Статус по данным ГНС
                            InternalStatus = NptInternalStatus.New,   // Начальный внутренний статус
                            UpdatedAt = DateTime.UtcNow               // Время создания
                        });
                        _logger.LogDebug("Добавлен НПТ {Num}", dto.Number);
                    }
                    else
                    {
                        // ============================================================
                        // Сценарий Б: Существующий банк - обновляем данные
                        // ============================================================
                        
                        // Обновляем данные из ГНС
                        existing.DebtSum = dto.DebtSum;
                        existing.GnsStatus = dto.Status;
                        
                        // ============================================================
                        // Логика обновления внутреннего статуса
                        // ============================================================
                        // Статусы ГНС:
                        // 2 - ожидает оплаты (не оплачен)
                        // 3 - полностью оплачен (закрыт)
                        // 4 - частично оплачен (остаток)
                        // ============================================================
                        
                        if (dto.Status == 2 || dto.Status == 4)
                        {
                            // Банк еще не оплачен или оплачен частично
                            // Возвращаем в очередь обработки (Worker 2 обработает его)
                            existing.InternalStatus = NptInternalStatus.New;
                            _logger.LogDebug("НПТ {Num} возвращен в очередь обработки (статус {Status})", 
                                dto.Number, dto.Status);
                        }
                        else if (dto.Status == 3)
                        {
                            // Банк полностью оплачен - закрываем
                            existing.InternalStatus = NptInternalStatus.ClosedExternally;
                            _logger.LogDebug("НПТ {Num} закрыт (статус 3 - оплачен)", dto.Number);
                        }
                        // Статус 0 или другие - оставляем без изменений
                        
                        // Сохраняем обновления в БД
                        await repo.UpdateAsync(existing);
                    }
                }
            }
            catch (Exception ex)
            {
                // Логируем ошибку, но не прерываем работу воркера
                _logger.LogError(ex, "IngestionWorker: ГНС недоступна");
                // Воркер продолжит работу на следующей итерации
            }
        }
        
        _logger.LogInformation("IngestionWorker остановлен");
    }
}