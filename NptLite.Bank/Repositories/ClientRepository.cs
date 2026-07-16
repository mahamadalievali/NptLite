using Microsoft.EntityFrameworkCore;
using NptLite.Bank.Data;
using NptLite.Bank.Models;

namespace NptLite.Bank.Repositories;

/// <summary>
/// Репозиторий для работы с сущностью Client (клиент банка).
/// Реализует интерфейс IClientRepository.
/// Отвечает за доступ к данным клиентов в базе данных.
/// </summary>
public class ClientRepository : IClientRepository
{
    // Контекст базы данных для выполнения запросов и операций
    private readonly BankDbContext _context;

    /// <summary>
    /// Конструктор репозитория. Получает контекст БД через Dependency Injection.
    /// </summary>
    /// <param name="context">Контекст базы данных банка</param>
    public ClientRepository(BankDbContext context) => _context = context;

    /// <summary>
    /// Находит клиента по ИНН (Taxpayer Identification Number).
    /// </summary>
    /// <param name="tin">ИНН клиента (строка, 10-14 символов)</param>
    /// <returns>
    /// Объект Client со всеми его счетами, если найден, иначе null.
    /// Асинхронный метод, выполняет запрос к БД.
    /// </returns>
    /// <remarks>
    /// Использует Include(c => c.Accounts) для загрузки всех счетов клиента
    /// в одном запросе (JOIN), чтобы избежать N+1 проблемы.
    /// </remarks>
    public async Task<Client?> FindByTinAsync(string tin) =>
        await _context.Clients
            .Include(c => c.Accounts)  // Подгружаем все счета клиента
            .FirstOrDefaultAsync(c => c.Tin == tin);

    /// <summary>
    /// Добавляет нового клиента в базу данных.
    /// </summary>
    /// <param name="client">Объект Client для добавления</param>
    /// <returns>Task (асинхронная операция)</returns>
    /// <remarks>
    /// После выполнения метода client.Id будет заполнен автоматически
    /// (сгенерирован базой данных).
    /// </remarks>
    public async Task AddAsync(Client client)
    {
        // Добавляем клиента в контекст (в память)
        _context.Clients.Add(client);
        
        // Сохраняем изменения в базе данных
        await _context.SaveChangesAsync();
    }
}