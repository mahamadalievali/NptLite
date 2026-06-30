namespace NptLite.Shared.Dtos;
public record GnsPaymentResultDto(bool Success, int? NewStatus, string? Error);
