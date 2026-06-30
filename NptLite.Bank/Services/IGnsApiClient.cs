using NptLite.Shared.Dtos;
namespace NptLite.Bank.Services;
public interface IGnsApiClient
{
    Task<List<GnsNptDto>> GetUnansweredAsync();
    Task<GnsNptDetailDto?> GetNptDetailAsync(string number);
    Task<GnsPaymentResultDto?> SendPaymentAsync(string nptNumber, decimal sum);
}
