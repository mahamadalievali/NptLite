using Microsoft.EntityFrameworkCore;
using NptLite.Bank.Data;
using NptLite.Bank.Models;

namespace NptLite.Bank.Repositories;

public class NptBankRepository : INptBankRepository
{
    private readonly BankDbContext _context;

    public NptBankRepository(BankDbContext context) => _context = context;

    public async Task<NptBank?> FindByNumberAsync(string number) =>
        await _context.NptBanks.FirstOrDefaultAsync(x => x.Number == number);

    public async Task<NptBank> CreateAsync(NptBank npt)
    {
        _context.NptBanks.Add(npt);
        await _context.SaveChangesAsync();
        return npt;
    }

    public async Task UpdateAsync(NptBank npt)
    {
        npt.UpdatedAt = DateTime.UtcNow;
        _context.NptBanks.Update(npt);
        await _context.SaveChangesAsync();
    }

    public async Task<List<NptBank>> GetPendingAsync(int batchSize) =>
        await _context.NptBanks
            .Where(x => x.InternalStatus == NptInternalStatus.New ||
                        x.InternalStatus == NptInternalStatus.WaitingFunds)
            .OrderBy(x => x.UpdatedAt)
            .Take(batchSize)
            .ToListAsync();

    public async Task<List<NptBank>> GetWaitingConfirmationAsync() =>
        await _context.NptBanks
            .Where(x => x.InternalStatus == NptInternalStatus.WaitingGnsConfirmation && x.RetryCount < 3)
            .ToListAsync();
}
