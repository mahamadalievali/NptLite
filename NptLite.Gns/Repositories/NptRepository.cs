using Microsoft.EntityFrameworkCore;
using NptLite.Gns.Data;
using NptLite.Gns.Models;

namespace NptLite.Gns.Repositories;

public class NptRepository : INptRepository
{
    private readonly GnsDbContext _context;

    public NptRepository(GnsDbContext context)
    {
        _context = context;
    }

    public async Task<List<NptEntity>> GetByStatusesAsync(int[] statuses)
    {
        return await _context.Npts
            .Include(x => x.Taxpayer)
            .Where(x => statuses.Contains(x.Status))
            .ToListAsync();
    }

    public async Task<NptEntity?> FindByNumberAsync(string number)
    {
        return await _context.Npts
            .Include(x => x.Taxpayer)
            .FirstOrDefaultAsync(x => x.Number == number);
    }

    public async Task<NptEntity> AddAsync(NptEntity entity)
    {
        _context.Npts.Add(entity);
        await _context.SaveChangesAsync();
        return entity;
    }

    public async Task UpdateAsync(NptEntity entity)
    {
        _context.Npts.Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task<List<NptEntity>> GetAllAsync()
    {
        return await _context.Npts
            .Include(x => x.Taxpayer)
            .ToListAsync();
    }

    public async Task<int> GetNextSequenceAsync()
    {
        var count = await _context.Npts.CountAsync();
        return count + 1;
    }
}
