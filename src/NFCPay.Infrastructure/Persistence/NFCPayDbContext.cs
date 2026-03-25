using Microsoft.EntityFrameworkCore;
using NFCPay.Domain.Entities;

namespace NFCPay.Infrastructure.Persistence;

public sealed class NFCPayDbContext : DbContext
{
    public NFCPayDbContext(DbContextOptions<NFCPayDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Device> Devices => Set<Device>();
    public DbSet<MerchantDriver> Merchants => Set<MerchantDriver>();
    public DbSet<Wallet> Wallets => Set<Wallet>();
    public DbSet<LedgerEntry> LedgerEntries => Set<LedgerEntry>();
    public DbSet<PaymentIntent> PaymentIntents => Set<PaymentIntent>();
    public DbSet<PaymentAttempt> PaymentAttempts => Set<PaymentAttempt>();
    public DbSet<NfcSession> NfcSessions => Set<NfcSession>();
    public DbSet<Settlement> Settlements => Set<Settlement>();
    public DbSet<Refund> Refunds => Set<Refund>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(NFCPayDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}

