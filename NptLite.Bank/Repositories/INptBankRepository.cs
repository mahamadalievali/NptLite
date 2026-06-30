using NptLite.Bank.Models;

namespace NptLite.Bank.Repositories;

public interface INptBankRepository
{
    Task<NptBank?> FindByNumberAsync(string number);
    Task<NptBank> CreateAsync(NptBank npt);
    Task UpdateAsync(NptBank npt);
    Task<List<NptBank>> GetPendingAsync(int batchSize);
    Task<List<NptBank>> GetWaitingConfirmationAsync();
}
