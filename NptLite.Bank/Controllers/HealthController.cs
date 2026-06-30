using Microsoft.AspNetCore.Mvc;
using NptLite.Bank.Data;
using NptLite.Bank.Models;
using NptLite.Bank.Repositories;

namespace NptLite.Bank.Controllers;

[ApiController]
[Route("api")]
public class HealthController : ControllerBase
{
    private readonly BankDbContext _db;
    private readonly IClientRepository _clientRepo;

    public HealthController(BankDbContext db, IClientRepository clientRepo)
    {
        _db = db;
        _clientRepo = clientRepo;
    }

    [HttpGet("health")]
    public IActionResult Health() => Ok(new { status = "healthy", timestamp = DateTime.UtcNow });

    [HttpPost("seed")]
    public async Task<IActionResult> Seed()
    {
        var testClients = new[]
        {
            new { Tin = "12345678901234", FullName = "ОсОО Ромашка",     Balance = 50000m },
            new { Tin = "98765432109876", FullName = "ИП Иванов Иван",   Balance = 5000m  },
            new { Tin = "11111111111111", FullName = "ОАО Бедный клиент", Balance = 100m   },
        };

        var created = new List<string>();
        foreach (var c in testClients)
        {
            if (await _clientRepo.FindByTinAsync(c.Tin) != null) continue;
            var client = new Client { Tin = c.Tin, FullName = c.FullName };
            await _clientRepo.AddAsync(client);
            _db.Accounts.Add(new Account { ClientId = client.Id, Balance = c.Balance });
            await _db.SaveChangesAsync();
            created.Add(c.FullName);
        }

        if (created.Count == 0) return Ok(new { message = "Клиенты уже существуют" });
        return Ok(new { message = "Созданы клиенты", clients = created });
    }
}
