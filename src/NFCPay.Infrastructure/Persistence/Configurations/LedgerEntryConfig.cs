using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NFCPay.Domain.Entities;
using NFCPay.Domain.Ids;

namespace NFCPay.Infrastructure.Persistence.Configurations;

public sealed class LedgerEntryConfig : IEntityTypeConfiguration<LedgerEntry>
{
    public void Configure(EntityTypeBuilder<LedgerEntry> b)
    {
        b.ToTable("ledger_entries");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id)
            .HasConversion(v => v.Value, v => new LedgerEntryId(v))
            .ValueGeneratedNever();

        b.Property(x => x.WalletId)
            .HasConversion(v => v.Value, v => new WalletId(v))
            .IsRequired();

        b.Property(x => x.EntryType).IsRequired();
        b.Property(x => x.ReferenceType).HasMaxLength(64).IsRequired();
        b.Property(x => x.ReferenceId).IsRequired();
        b.Property(x => x.CreatedAt).IsRequired();

        b.OwnsOne(x => x.Money, owned =>
        {
            owned.Property(m => m.Amount).HasColumnName("amount").HasPrecision(18, 2);
            owned.OwnsOne(m => m.Currency, c =>
            {
                c.Property(x => x.Code).HasColumnName("currency").HasMaxLength(8);
            });
        });

        b.HasIndex(x => x.WalletId);
        b.HasIndex(x => new { x.ReferenceType, x.ReferenceId });
    }
}

