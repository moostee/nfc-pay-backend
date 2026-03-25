using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NFCPay.Domain.Entities;
using NFCPay.Domain.Ids;

namespace NFCPay.Infrastructure.Persistence.Configurations;

public sealed class SettlementConfig : IEntityTypeConfiguration<Settlement>
{
    public void Configure(EntityTypeBuilder<Settlement> b)
    {
        b.ToTable("settlements");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id)
            .HasConversion(v => v.Value, v => new SettlementId(v))
            .ValueGeneratedNever();

        b.Property(x => x.MerchantId)
            .HasConversion(v => v.Value, v => new MerchantId(v))
            .IsRequired();

        b.Property(x => x.Status).IsRequired();
        b.Property(x => x.CreatedAt).IsRequired();

        b.OwnsOne(x => x.Amount, owned =>
        {
            owned.Property(m => m.Amount).HasColumnName("amount").HasPrecision(18, 2);
            owned.OwnsOne(m => m.Currency, c =>
            {
                c.Property(x => x.Code).HasColumnName("currency").HasMaxLength(8);
            });
        });
    }
}

