using Microsoft.EntityFrameworkCore;
using NptLite.Bank.Data;
using NptLite.Bank.Models;

namespace NptLite.Bank.Repositories;

/// <summary>
/// Репозиторий для работы с сущностью Account (банковский счет).
/// Реализует интерфейс IAccountRepository.
/// Отвечает за доступ к данным счетов в базе данных.
/// </summary>
public class AccountRepository : IAccountRepository
{
    // Контекст базы данных для выполнения запросов и операций
    private readonly BankDbContext _context;

    /// <summary>
    /// Конструктор репозитория. Получает контекст БД через Dependency Injection.
    /// </summary>
    /// <param name="context">Контекст базы данных банка</param>
    public AccountRepository(BankDbContext context) => _context = context;

    /// <summary>
    /// Получает первый (и обычно единственный) счет клиента по его идентификатору.
    /// </summary>
    /// <param name="clientId">Идентификатор клиента</param>
    /// <returns>
    /// Объект Account, если найден, иначе null.
    /// Асинхронный метод, выполняет запрос к БД.
    /// </returns>
    /// <remarks>
    /// Используется когда у клиента может быть только один счет.
    /// Если у клиента несколько счетов, нужно использовать другой метод.
    /// </remarks>
    public async Task<Account?> GetFirstByClientIdAsync(int clientId) =>
        await _context.Accounts
            .FirstOrDefaultAsync(a => a.ClientId == clientId);

    /// <summary>
    /// Обновляет существующий счет в базе данных.
    /// </summary>
    /// <param name="account">Объект Account с обновленными данными</param>
    /// <returns>Task (асинхронная операция)</returns>
    /// <remarks>
    /// Сохраняет изменения в БД. EF Core отслеживает изменения автоматически,
    /// поэтому просто вызываем Update и SaveChangesAsync.
    /// </remarks>
    public async Task UpdateAsync(Account account)
    {
        // Помечаем сущность как измененную (EF Core начнет отслеживать изменения)
        _context.Accounts.Update(account);
        
        // Сохраняем все изменения в базе данных
        await _context.SaveChangesAsync();
    }
}