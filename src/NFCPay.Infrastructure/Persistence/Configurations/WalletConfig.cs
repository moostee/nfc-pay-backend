using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NFCPay.Domain.Entities;
using NFCPay.Domain.Ids;
using NFCPay.Domain.ValueObjects;

namespace NFCPay.Infrastructure.Persistence.Configurations;

public sealed class WalletConfig : IEntityTypeConfiguration<Wallet>
{
    public void Configure(EntityTypeBuilder<Wallet> b)
    {
        b.ToTable("wallets");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id)
            .HasConversion(v => v.Value, v => new WalletId(v))
            .ValueGeneratedNever();

        b.Property(x => x.OwnerType).HasMaxLength(16).IsRequired();
        b.Property(x => x.OwnerId).IsRequired();

        b.OwnsOne(x => x.Currency, owned =>
        {
            owned.Property(c => c.Code).HasColumnName("currency").HasMaxLength(8);
        });

        b.Property(x => x.CreatedAt).IsRequired();

        // Uniqueness across (owner_type, owner_id, currency) is enforced via SQL in migrations/001_init.sql for MVP.
        b.HasIndex(x => new { x.OwnerType, x.OwnerId });
    }
}

