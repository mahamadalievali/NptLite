namespace NptLite.Bank.Models;

public class NptBank
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public string Tin { get; set; } = string.Empty;
    public decimal DebtSum { get; set; }
    public int GnsStatus { get; set; }
    public string InternalStatus { get; set; } = NptInternalStatus.New;
    public int RetryCount { get; set; } = 0;
    public DateTime? LastRetryAt { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<BankTransaction> BankTransactions { get; set; } = new List<BankTransaction>();
}
