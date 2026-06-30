using Microsoft.EntityFrameworkCore;
using NptLite.Gns.Models;

namespace NptLite.Gns.Data;

public class GnsDbContext : DbContext
{
    public GnsDbContext(DbContextOptions<GnsDbContext> options) : base(options) { }

    public DbSet<Taxpayer> Taxpayers => Set<Taxpayer>();
    public DbSet<NptEntity> Npts => Set<NptEntity>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<Taxpayer>(e =>
        {
            e.ToTable("Taxpayers");
            e.HasKey(x => x.Id);
            e.Property(x => x.Tin).HasMaxLength(14).IsRequired();
            e.HasIndex(x => x.Tin).IsUnique();
            e.Property(x => x.FullName).HasMaxLength(255).IsRequired();
        });

        mb.Entity<NptEntity>(e =>
        {
            e.ToTable("Npts");
            e.HasKey(x => x.Id);
            e.Property(x => x.Number).HasMaxLength(20).IsRequired();
            e.HasIndex(x => x.Number).IsUnique();
            e.Property(x => x.DebtSum).HasColumnType("decimal(15,2)");
            e.Property(x => x.PaidSum).HasColumnType("decimal(15,2)");
            e.HasOne(x => x.Taxpayer)
                .WithMany(x => x.Npts)
                .HasForeignKey(x => x.TaxpayerId);
        });
    }
}
