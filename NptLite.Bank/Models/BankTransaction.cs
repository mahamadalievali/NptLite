namespace NptLite.Bank.Models;

public class BankTransaction
{
    public int Id { get; set; }
    public int NptBankId { get; set; }
    public NptBank NptBank { get; set; } = null!;
    public int AccountId { get; set; }
    public Account Account { get; set; } = null!;
    public decimal Amount { get; set; }
    public string FromAccount { get; set; } = string.Empty;
    public string ToAccount { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsReversed { get; set; } = false;
}
