using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NFCPay.Domain.Entities;
using NFCPay.Domain.Ids;
using NFCPay.Domain.ValueObjects;

namespace NFCPay.Infrastructure.Persistence.Configurations;

public sealed class PaymentIntentConfig : IEntityTypeConfiguration<PaymentIntent>
{
    public void Configure(EntityTypeBuilder<PaymentIntent> b)
    {
        b.ToTable("payment_intents");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id)
            .HasConversion(v => v.Value, v => new PaymentIntentId(v))
            .ValueGeneratedNever();

        b.Property(x => x.MerchantId)
            .HasConversion(v => v.Value, v => new MerchantId(v));

        b.Property(x => x.Nonce).HasMaxLength(64).IsRequired();
        b.HasIndex(x => x.Nonce).IsUnique();

        b.Property(x => x.Status).IsRequired();
        b.Property(x => x.CreatedAt).IsRequired();
        b.Property(x => x.ExpiresAt).IsRequired();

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

