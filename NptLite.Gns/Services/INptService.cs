using NptLite.Gns.Models;
using NptLite.Shared.Dtos;

namespace NptLite.Gns.Services;

public interface INptService
{
    Task<List<NptResponseDto>> GetUnansweredAsync();
    Task<NptDetailDto?> GetDetailAsync(string number);
    Task<PaymentResultDto> ApplyPaymentAsync(PaymentRequestDto dto);
    Task<NptEntity> CreateAsync(CreateNptRequestDto dto);
    Task<List<NptEntity>> GetAllAsync();
}
