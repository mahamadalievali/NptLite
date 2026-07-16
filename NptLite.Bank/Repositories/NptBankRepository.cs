using Microsoft.EntityFrameworkCore;
using NptLite.Bank.Data;
using NptLite.Bank.Models;

namespace NptLite.Bank.Repositories;

/// <summary>
/// Репозиторий для работы с сущностью NptBank (банк-участник НПТ).
/// Реализует интерфейс INptBankRepository.
/// Отвечает за доступ к данным банков в базе данных.
/// </summary>
public class NptBankRepository : INptBankRepository
{
    // Контекст базы данных для выполнения запросов и операций
    private readonly BankDbContext _context;

    /// <summary>
    /// Конструктор репозитория. Получает контекст БД через Dependency Injection.
    /// </summary>
    /// <param name="context">Контекст базы данных банка</param>
    public NptBankRepository(BankDbContext context) => _context = context;

    /// <summary>
    /// Находит банк по его регистрационному номеру.
    /// </summary>
    /// <param name="number">Регистрационный номер банка (уникальный идентификатор)</param>
    /// <returns>
    /// Объект NptBank, если найден, иначе null.
    /// Асинхронный метод, выполняет запрос к БД.
    /// </returns>
    /// <remarks>
    /// Используется для быстрого поиска банка по номеру.
    /// В БД создан уникальный индекс по полю Number, поэтому запрос выполняется быстро.
    /// </remarks>
    public async Task<NptBank?> FindByNumberAsync(string number) =>
        await _context.NptBanks
            .FirstOrDefaultAsync(x => x.Number == number);

    /// <summary>
    /// Создает нового банка-участника в системе НПТ.
    /// </summary>
    /// <param name="npt">Объект NptBank для добавления</param>
    /// <returns>Созданный объект NptBank с заполненным Id</returns>
    /// <remarks>
    /// После выполнения метода npt.Id будет сгенерирован базой данных.
    /// Внутренний статус должен быть установлен перед вызовом (обычно "New").
    /// </remarks>
    public async Task<NptBank> CreateAsync(NptBank npt)
    {
        // Добавляем банк в контекст (в память)
        _context.NptBanks.Add(npt);
        
        // Сохраняем изменения в базе данных
        await _context.SaveChangesAsync();
        
        // Возвращаем созданный объект (с заполненным Id)
        return npt;
    }

    /// <summary>
    /// Обновляет данные существующего банка.
    /// </summary>
    /// <param name="npt">Объект NptBank с обновленными данными</param>
    /// <returns>Task (асинхронная операция)</returns>
    /// <remarks>
    /// Автоматически обновляет поле UpdatedAt на текущее время UTC.
    /// Сохраняет изменения в БД.
    /// </remarks>
    public async Task UpdateAsync(NptBank npt)
    {
        // Обновляем время последнего изменения
        npt.UpdatedAt = DateTime.UtcNow;
        
        // Помечаем сущность как измененную
        _context.NptBanks.Update(npt);
        
        // Сохраняем изменения в базе данных
        await _context.SaveChangesAsync();
    }

    /// <summary>
    /// Получает список банков, ожидающих обработки (пакетная обработка).
    /// </summary>
    /// <param name="batchSize">Максимальное количество банков для получения</param>
    /// <returns>
    /// Список банков со статусами "New" или "WaitingFunds",
    /// отсортированный по времени обновления (старые сначала),
    /// ограниченный размером batchSize.
    /// </returns>
    /// <remarks>
    /// Используется для пакетной обработки:
    /// - Получение новых банков для проверки
    /// - Обработка банков, ожидающих зачисления средств
    /// - Пагинация для избежания перегрузки системы
    /// </remarks>
    public async Task<List<NptBank>> GetPendingAsync(int batchSize) =>
        await _context.NptBanks
            // Фильтруем по статусам "Новый" или "Ожидает средства"
            .Where(x => x.InternalStatus == NptInternalStatus.New ||
                        x.InternalStatus == NptInternalStatus.WaitingFunds)
            // Сортируем от старых к новым (FIFO - First In, First Out)
            .OrderBy(x => x.UpdatedAt)
            // Ограничиваем размер выборки
            .Take(batchSize)
            // Выполняем запрос и получаем список
            .ToListAsync();

    /// <summary>
    /// Получает список банков, ожидающих подтверждения от ГНС.
    /// </summary>
    /// <returns>
    /// Список банков со статусом "WaitingGnsConfirmation" 
    /// и количеством попыток менее 3-х.
    /// </returns>
    /// <remarks>
    /// Используется для повторной проверки банков через API ГНС.
    /// Ограничение RetryCount < 3 предотвращает бесконечные повторные попытки.
    /// Банки с 3+ неудачными попытками должны быть обработаны вручную или помечены как ошибка.
    /// </remarks>
    public async Task<List<NptBank>> GetWaitingConfirmationAsync() =>
        await _context.NptBanks
            // Фильтруем по статусу ожидания подтверждения ГНС
            .Where(x => x.InternalStatus == NptInternalStatus.WaitingGnsConfirmation 
                        && x.RetryCount < 3)
            // Выполняем запрос и получаем список
            .ToListAsync();
}