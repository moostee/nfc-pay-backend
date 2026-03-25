using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NFCPay.Domain.Entities;
using NFCPay.Domain.Ids;

namespace NFCPay.Infrastructure.Persistence.Configurations;

public sealed class MerchantConfig : IEntityTypeConfiguration<MerchantDriver>
{
    public void Configure(EntityTypeBuilder<MerchantDriver> b)
    {
        b.ToTable("merchants");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id)
            .HasConversion(v => v.Value, v => new MerchantId(v))
            .ValueGeneratedNever();

        b.Property(x => x.DisplayName).HasMaxLength(256).IsRequired();
        b.Property(x => x.CreatedAt).IsRequired();
    }
}

