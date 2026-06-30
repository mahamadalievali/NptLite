namespace NptLite.Gns.Models;

public class Taxpayer
{
    public int Id { get; set; }
    public string Tin { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public ICollection<NptEntity> Npts { get; set; } = new List<NptEntity>();
}
