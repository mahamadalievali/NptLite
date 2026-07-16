using Microsoft.AspNetCore.Mvc;
using NptLite.Bank.Data;
using NptLite.Bank.Models;
using NptLite.Bank.Repositories;

namespace NptLite.Bank.Controllers;

/// <summary>
/// Контроллер для проверки работоспособности сервиса и инициализации тестовых данных.
/// Используется как вспомогательный инструмент для тестирования mock-банка.
/// </summary>
[ApiController]
[Route("api")] // Базовый маршрут для всех эндпоинтов контроллера: /api/...
public class HealthController : ControllerBase
{
    // Контекст базы данных (Entity Framework Core) для работы с таблицами
    private readonly BankDbContext _db;
    
    // Репозиторий для выполнения операций с клиентами (инкапсулирует логику доступа к данным)
    private readonly IClientRepository _clientRepo;

    /// <summary>
    /// Конструктор контроллера. Получает зависимости через Dependency Injection (DI).
    /// </summary>
    /// <param name="db">Контекст базы данных</param>
    /// <param name="clientRepo">Репозиторий клиентов</param>
    public HealthController(BankDbContext db, IClientRepository clientRepo)
    {
        _db = db;
        _clientRepo = clientRepo;
    }

    /// <summary>
    /// Эндпоинт для проверки состояния сервиса (health check).
    /// Используется мониторингом (например, Docker/Kubernetes) чтобы убедиться, что приложение работает.
    /// </summary>
    /// <returns>JSON с статусом "healthy" и текущим временем в UTC</returns>
    /// <response code="200">Сервис работает нормально</response>
    [HttpGet("health")] // GET /api/health
    public IActionResult Health() => Ok(new { status = "healthy", timestamp = DateTime.UtcNow });

    /// <summary>
    /// Эндпоинт для заполнения базы данных тестовыми клиентами.
    /// Используется для быстрого создания стартовых данных при разработке или тестировании.
    /// </summary>
    /// <remarks>
    /// Создает трех предопределенных клиентов (ОсОО Ромашка, ИП Иванов, ОАО Бедный клиент) 
    /// с разными балансами, если они еще не существуют в БД.
    /// </remarks>
    /// <returns>
    /// - 200 OK: сообщение о создании новых клиентов или что они уже существуют
    /// </returns>
    [HttpPost("seed")] // POST /api/seed
    public async Task<IActionResult> Seed()
    {
        // Массив тестовых данных: ИНН, полное имя и начальный баланс
        var testClients = new[]
        {
            new { Tin = "12345678901234", FullName = "ОсОО Ромашка",     Balance = 50000m }, // Юрлицо с большим балансом
            new { Tin = "98765432109876", FullName = "ИП Иванов Иван",   Balance = 5000m  }, // ИП со средним балансом
            new { Tin = "11111111111111", FullName = "ОАО Бедный клиент", Balance = 100m   }, // Клиент с малым балансом (для теста ошибок)
        };

        // Список для хранения имен созданных клиентов (для ответа клиенту)
        var created = new List<string>();

        // Перебираем каждого тестового клиента
        foreach (var c in testClients)
        {
            // Проверяем, есть ли уже клиент с таким ИНН в БД (чтобы избежать дубликатов)
            if (await _clientRepo.FindByTinAsync(c.Tin) != null)
                continue; // Если есть - пропускаем

            // Создаем нового клиента
            var client = new Client { Tin = c.Tin, FullName = c.FullName };
            
            // Добавляем клиента в репозиторий (в памяти)
            await _clientRepo.AddAsync(client);
            
            // Создаем для него банковский счет с указанным балансом
            // Важно: счет привязывается к клиенту через ClientId (после сохранения клиента у него появится Id)
            _db.Accounts.Add(new Account { ClientId = client.Id, Balance = c.Balance });
            
            // Сохраняем все изменения в базе данных атомарно (одна транзакция)
            await _db.SaveChangesAsync();
            
            // Запоминаем имя созданного клиента для ответа
            created.Add(c.FullName);
        }

        // Формируем ответ в зависимости от того, были ли созданы новые клиенты
        if (created.Count == 0) 
            return Ok(new { message = "Клиенты уже существуют" });
        
        return Ok(new { message = "Созданы клиенты", clients = created });
    }
}