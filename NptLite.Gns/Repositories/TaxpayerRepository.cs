using Microsoft.EntityFrameworkCore;
using NptLite.Gns.Data;
using NptLite.Gns.Models;

namespace NptLite.Gns.Repositories;

public class TaxpayerRepository : ITaxpayerRepository
{
    private readonly GnsDbContext _context;

    public TaxpayerRepository(GnsDbContext context)
    {
        _context = context;
    }

    public async Task<Taxpayer?> FindByTinAsync(string tin)
    {
        return await _context.Taxpayers.FirstOrDefaultAsync(x => x.Tin == tin);
    }

    public async Task<Taxpayer> AddAsync(Taxpayer taxpayer)
    {
        _context.Taxpayers.Add(taxpayer);
        await _context.SaveChangesAsync();
        return taxpayer;
    }
}
