namespace NptLite.Bank.Models;

/// <summary>
/// Модель банка-участника НПТ (Накопительно-пенсионная система).
/// Хранит информацию о банке, его статусе и задолженности.
/// </summary>
public class NptBank
{
    /// <summary>
    /// Уникальный идентификатор банка (первичный ключ в БД).
    /// Автоматически генерируется при создании.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Регистрационный номер банка (уникальный идентификатор).
    /// Используется для идентификации банка в системе НПТ.
    /// Инициализируется пустой строкой (не null).
    /// </summary>
    /// <remarks>
    /// В БД создан уникальный индекс по этому полю (не может быть двух банков с одинаковым номером).
    /// Максимальная длина - 20 символов.
    /// </remarks>
    public string Number { get; set; } = string.Empty;

    /// <summary>
    /// ИНН банка (Идентификационный Номер Налогоплательщика).
    /// Уникальный идентификатор для налогового учета банка.
    /// Инициализируется пустой строкой (не null).
    /// </summary>
    public string Tin { get; set; } = string.Empty;

    /// <summary>
    /// Сумма задолженности банка перед системой НПТ.
    /// Хранится как decimal с точностью 2 знака после запятой.
    /// Положительное значение означает задолженность, отрицательное - переплату.
    /// </summary>
    public decimal DebtSum { get; set; }

    /// <summary>
    /// Статус банка по данным ГНС (Государственной Налоговой Службы).
    /// Хранится как int (значение из enum GnsStatusType).
    /// </summary>
    /// <remarks>
    /// Возможные значения (из enum):
    /// - 0: Unknown - статус неизвестен
    /// - 1: Active - банк активен
    /// - 2: Suspended - деятельность приостановлена
    /// - 3: Liquidated - банк ликвидирован
    /// - 4: Bankruptcy - банкротство
    /// </remarks>
    public int GnsStatus { get; set; }

    /// <summary>
    /// Внутренний статус банка в системе НПТ.
    /// Хранится как строка для гибкости (можно добавлять новые статусы без изменения кода).
    /// Инициализируется значением "New" (новый банк).
    /// </summary>
    /// <remarks>
    /// Возможные значения (из класса NptInternalStatus):
    /// - "New" - новый банк, ожидает проверки
    /// - "Active" - активен, участвует в системе
    /// - "Blocked" - заблокирован (временная блокировка)
    /// - "UnderReview" - на проверке
    /// - "Suspended" - приостановлен
    /// - "Archived" - архивный (неактивный)
    /// </remarks>
    public string InternalStatus { get; set; } = NptInternalStatus.New;

    /// <summary>
    /// Количество повторных попыток при неудачных операциях.
    /// Используется для механизма ретраев (retry) при ошибках связи или временных сбоях.
    /// По умолчанию 0 (попыток не было).
    /// </summary>
    public int RetryCount { get; set; } = 0;

    /// <summary>
    /// Время последней повторной попытки.
    /// Может быть null, если попыток не было.
    /// Используется для определения, когда была последняя неудачная операция.
    /// </summary>
    public DateTime? LastRetryAt { get; set; }

    /// <summary>
    /// Время последнего обновления записи о банке.
    /// Автоматически устанавливается на текущее время (UTC) при создании.
    /// Обновляется при каждом изменении данных банка.
    /// </summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Навигационное свойство - коллекция транзакций, проведенных банком.
    /// Позволяет получить историю всех операций, в которых участвовал данный банк.
    /// Инициализируется пустым списком по умолчанию.
    /// </summary>
    /// <remarks>
    /// Связь "один ко многим": один банк может проводить много транзакций.
    /// При загрузке банка из БД транзакции можно подгрузить через Include:
    /// db.NptBanks.Include(b => b.BankTransactions).FirstOrDefault(b => b.Id == id);
    /// </remarks>
    public ICollection<BankTransaction> BankTransactions { get; set; } = new List<BankTransaction>();
}

/// <summary>
/// Статический класс с константами для внутренних статусов банка.
/// Используется для унификации значений статусов в коде.
/// </summary>
public static class NptInternalStatus
{
    /// <summary>Новый банк, ожидает проверки</summary>
    public const string New = "New";
    
    /// <summary>Активный банк, участвует в системе</summary>
    public const string Active = "Active";
    
    /// <summary>Заблокирован (временная блокировка)</summary>
    public const string Blocked = "Blocked";
    
    /// <summary>На проверке</summary>
    public const string UnderReview = "UnderReview";
    
    /// <summary>Приостановлен</summary>
    public const string Suspended = "Suspended";
    
    /// <summary>Архивный (неактивный)</summary>
    public const string Archived = "Archived";
}

/// <summary>
/// Enum для статусов банка по данным ГНС.
/// </summary>
public enum GnsStatusType
{
    /// <summary>Статус неизвестен (данные не получены)</summary>
    Unknown = 0,
    
    /// <summary>Банк активен</summary>
    Active = 1,
    
    /// <summary>Деятельность приостановлена</summary>
    Suspended = 2,
    
    /// <summary>Банк ликвидирован</summary>
    Liquidated = 3,
    
    /// <summary>Банкротство</summary>
    Bankruptcy = 4
}