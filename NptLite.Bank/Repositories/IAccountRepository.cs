using NptLite.Bank.Models;
namespace NptLite.Bank.Repositories;
public interface IAccountRepository
{
    Task<Account?> GetFirstByClientIdAsync(int clientId);
    Task UpdateAsync(Account account);
}
