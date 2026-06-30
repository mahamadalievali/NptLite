using NptLite.Bank.Models;
namespace NptLite.Bank.Repositories;
public interface IClientRepository
{
    Task<Client?> FindByTinAsync(string tin);
    Task AddAsync(Client client);
}
