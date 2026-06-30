namespace NptLite.Shared.Dtos;
public record PaymentResultDto(bool Success, int? NewStatus, string? Error);
