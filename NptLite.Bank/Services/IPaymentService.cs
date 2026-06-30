using NptLite.Bank.Models;
namespace NptLite.Bank.Services;
public interface IPaymentService
{
    Task ProcessNptAsync(NptBank npt);
    Task RetryConfirmationAsync(NptBank npt);
}
