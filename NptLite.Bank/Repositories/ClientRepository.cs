using Microsoft.EntityFrameworkCore;
using NptLite.Bank.Data;
using NptLite.Bank.Models;

namespace NptLite.Bank.Repositories;

public class ClientRepository : IClientRepository
{
    private readonly BankDbContext _context;
    public ClientRepository(BankDbContext context) => _context = context;

    public async Task<Client?> FindByTinAsync(string tin) =>
        await _context.Clients.Include(c => c.Accounts).FirstOrDefaultAsync(c => c.Tin == tin);

    public async Task AddAsync(Client client)
    {
        _context.Clients.Add(client);
        await _context.SaveChangesAsync();
    }
}
