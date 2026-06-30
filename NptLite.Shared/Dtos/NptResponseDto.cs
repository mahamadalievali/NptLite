namespace NptLite.Shared.Dtos;
public record NptResponseDto(string Number, string Tin, string FullName, decimal DebtSum, int Status, DateTime CreatedAt);
