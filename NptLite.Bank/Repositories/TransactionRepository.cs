using Microsoft.EntityFrameworkCore;
using NptLite.Bank.Data;
using NptLite.Bank.Models;

namespace NptLite.Bank.Repositories;

public class TransactionRepository : ITransactionRepository
{
    private readonly BankDbContext _context;
    public TransactionRepository(BankDbContext context) => _context = context;

    public async Task AddRangeAsync(IEnumerable<BankTransaction> transactions)
    {
        await _context.BankTransactions.AddRangeAsync(transactions);
        await _context.SaveChangesAsync();
    }

    public async Task MarkReversedByNptBankIdAsync(int nptBankId)
    {
        var txs = await _context.BankTransactions.Where(t => t.NptBankId == nptBankId).ToListAsync();
        foreach (var t in txs) t.IsReversed = true;
        await _context.SaveChangesAsync();
    }
}
