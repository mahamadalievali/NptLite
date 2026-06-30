using Microsoft.EntityFrameworkCore;
using NptLite.Bank.Models;

namespace NptLite.Bank.Data;

public class BankDbContext : DbContext
{
    public BankDbContext(DbContextOptions<BankDbContext> options) : base(options) { }

    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<NptBank> NptBanks => Set<NptBank>();
    public DbSet<BankTransaction> BankTransactions => Set<BankTransaction>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<Client>(e =>
        {
            e.ToTable("Clients");
            e.HasKey(x => x.Id);
            e.Property(x => x.Tin).HasMaxLength(14).IsRequired();
            e.HasIndex(x => x.Tin).IsUnique();
            e.Property(x => x.FullName).HasMaxLength(255).IsRequired();
        });

        mb.Entity<Account>(e =>
        {
            e.ToTable("Accounts");
            e.HasKey(x => x.Id);
            e.Property(x => x.Balance).HasColumnType("decimal(15,2)");
            e.HasOne(x => x.Client).WithMany(x => x.Accounts).HasForeignKey(x => x.ClientId);
        });

        mb.Entity<NptBank>(e =>
        {
            e.ToTable("NptBanks");
            e.HasKey(x => x.Id);
            e.Property(x => x.Number).HasMaxLength(20).IsRequired();
            e.HasIndex(x => x.Number).IsUnique();
            e.Property(x => x.DebtSum).HasColumnType("decimal(15,2)");
            e.Property(x => x.InternalStatus).HasMaxLength(50).IsRequired();
        });

        mb.Entity<BankTransaction>(e =>
        {
            e.ToTable("BankTransactions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Amount).HasColumnType("decimal(15,2)");
            e.Property(x => x.FromAccount).HasMaxLength(50).IsRequired();
            e.Property(x => x.ToAccount).HasMaxLength(50).IsRequired();
            e.Property(x => x.Type).HasMaxLength(20).IsRequired();
            e.HasOne(x => x.NptBank).WithMany(x => x.BankTransactions).HasForeignKey(x => x.NptBankId);
            e.HasOne(x => x.Account).WithMany(x => x.Transactions).HasForeignKey(x => x.AccountId);
        });
    }
}
