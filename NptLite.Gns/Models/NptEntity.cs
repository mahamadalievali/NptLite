namespace NptLite.Gns.Models;

public class NptEntity
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public int TaxpayerId { get; set; }
    public Taxpayer Taxpayer { get; set; } = null!;
    public decimal DebtSum { get; set; }
    public decimal PaidSum { get; set; } = 0m;
    public int Status { get; set; } = 2; // 2=Выставлено, 3=Исполнено, 4=Частично
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
