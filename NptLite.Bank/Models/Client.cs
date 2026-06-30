namespace NptLite.Bank.Models;

public class Client
{
    public int Id { get; set; }
    public string Tin { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public long? TelegramChatId { get; set; }
    public ICollection<Account> Accounts { get; set; } = new List<Account>();
}
