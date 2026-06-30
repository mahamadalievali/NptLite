using Microsoft.EntityFrameworkCore;
using NptLite.Bank.Data;
using NptLite.Bank.Models;

namespace NptLite.Bank.Repositories;

public class AccountRepository : IAccountRepository
{
    private readonly BankDbContext _context;
    public AccountRepository(BankDbContext context) => _context = context;

    public async Task<Account?> GetFirstByClientIdAsync(int clientId) =>
        await _context.Accounts.FirstOrDefaultAsync(a => a.ClientId == clientId);

    public async Task UpdateAsync(Account account)
    {
        _context.Accounts.Update(account);
        await _context.SaveChangesAsync();
    }
}
