using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NFCPay.Domain.Entities;
using NFCPay.Domain.Ids;

namespace NFCPay.Infrastructure.Persistence.Configurations;

public sealed class DeviceConfig : IEntityTypeConfiguration<Device>
{
    public void Configure(EntityTypeBuilder<Device> b)
    {
        b.ToTable("devices");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id)
            .HasConversion(v => v.Value, v => new DeviceId(v))
            .ValueGeneratedNever();

        b.Property(x => x.UserId)
            .HasConversion(v => v.Value, v => new UserId(v))
            .IsRequired();

        b.Property(x => x.BoundAt).IsRequired();
        b.Property(x => x.Platform).HasMaxLength(32).IsRequired();
        b.Property(x => x.AppVersion).HasMaxLength(32).IsRequired();
        b.Property(x => x.DevicePublicKey);

        b.HasIndex(x => x.UserId);
    }
}

