using Microsoft.EntityFrameworkCore;
using NptLite.Bank.Models;

namespace NptLite.Bank.Data;

public static class DbSeeder
{
    // Заполняет тестовых клиентов автоматически при первом старте,
    // чтобы банк не был "мёртвым" сразу после git clone + dotnet run.
    public static async Task SeedAsync(BankDbContext db)
    {
        if (await db.Clients.AnyAsync()) return;

        var testClients = new[]
        {
            new { Tin = "12345678901234", FullName = "ОсОО Ромашка",      Balance = 50000m },
            new { Tin = "98765432109876", FullName = "ИП Иванов Иван",    Balance = 5000m  },
            new { Tin = "11111111111111", FullName = "ОАО Бедный клиент", Balance = 100m   },
        };

        foreach (var c in testClients)
        {
            var client = new Client { Tin = c.Tin, FullName = c.FullName };
            db.Clients.Add(client);
            await db.SaveChangesAsync(); // нужен Id клиента для счёта

            db.Accounts.Add(new Account { ClientId = client.Id, Balance = c.Balance });
        }

        await db.SaveChangesAsync();
    }
}