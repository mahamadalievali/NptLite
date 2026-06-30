using NptLite.Bank.Models;
namespace NptLite.Bank.Repositories;
public interface ITransactionRepository
{
    Task AddRangeAsync(IEnumerable<BankTransaction> transactions);
    Task MarkReversedByNptBankIdAsync(int nptBankId);
}
