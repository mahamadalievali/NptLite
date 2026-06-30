using NptLite.Gns.Models;

namespace NptLite.Gns.Repositories;

public interface ITaxpayerRepository
{
    Task<Taxpayer?> FindByTinAsync(string tin);
    Task<Taxpayer> AddAsync(Taxpayer taxpayer);
}
