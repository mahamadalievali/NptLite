namespace NptLite.Bank.Models;

public class Account
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public Client Client { get; set; } = null!;
    public decimal Balance { get; set; }
    public bool IsBlocked { get; set; } = false;
    public ICollection<BankTransaction> Transactions { get; set; } = new List<BankTransaction>();
}
