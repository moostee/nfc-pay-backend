using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NFCPay.Domain.Entities;
using NFCPay.Domain.Ids;

namespace NFCPay.Infrastructure.Persistence.Configurations;

public sealed class RefundConfig : IEntityTypeConfiguration<Refund>
{
    public void Configure(EntityTypeBuilder<Refund> b)
    {
        b.ToTable("refunds");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id)
            .HasConversion(v => v.Value, v => new RefundId(v))
            .ValueGeneratedNever();

        b.Property(x => x.PaymentAttemptId)
            .HasConversion(v => v.Value, v => new PaymentAttemptId(v))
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

