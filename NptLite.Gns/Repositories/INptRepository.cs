using NptLite.Gns.Models;

namespace NptLite.Gns.Repositories;

public interface INptRepository
{
    Task<List<NptEntity>> GetByStatusesAsync(int[] statuses);
    Task<NptEntity?> FindByNumberAsync(string number);
    Task<NptEntity> AddAsync(NptEntity entity);
    Task UpdateAsync(NptEntity entity);
    Task<List<NptEntity>> GetAllAsync();
    Task<int> GetNextSequenceAsync();
}
