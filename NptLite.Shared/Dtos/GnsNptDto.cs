namespace NptLite.Shared.Dtos;
public record GnsNptDto(string Number, string Tin, string FullName, decimal DebtSum, int Status, DateTime CreatedAt);
