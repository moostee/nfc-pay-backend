using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NFCPay.Domain.Entities;
using NFCPay.Domain.Ids;

namespace NFCPay.Infrastructure.Persistence.Configurations;

public sealed class NfcSessionConfig : IEntityTypeConfiguration<NfcSession>
{
    public void Configure(EntityTypeBuilder<NfcSession> b)
    {
        b.ToTable("nfc_sessions");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id)
            .HasConversion(v => v.Value, v => new NfcSessionId(v))
            .ValueGeneratedNever();

        b.Property(x => x.SessionType).IsRequired();
        b.Property(x => x.TokenHash).HasMaxLength(128).IsRequired();

        b.Property(x => x.PassengerDeviceId)
            .HasConversion(
                v => v == null ? (Guid?)null : v.Value.Value,
                v => v == null ? null : new DeviceId(v.Value))
            .IsRequired(false);

        b.Property(x => x.CreatedAt).IsRequired();

        b.HasIndex(x => x.TokenHash);
    }
}

