namespace NptLite.Shared.Dtos;
public record ReceiptDto(string NptNumber, string Tin, string ClientFullName, decimal DebtSum, decimal Commission, decimal TotalDebited, DateTime PaidAt);
