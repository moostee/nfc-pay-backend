using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NFCPay.Domain.Entities;
using NFCPay.Domain.Ids;

namespace NFCPay.Infrastructure.Persistence.Configurations;

public sealed class PaymentAttemptConfig : IEntityTypeConfiguration<PaymentAttempt>
{
    public void Configure(EntityTypeBuilder<PaymentAttempt> b)
    {
        b.ToTable("payment_attempts");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id)
            .HasConversion(v => v.Value, v => new PaymentAttemptId(v))
            .ValueGeneratedNever();

        b.Property(x => x.IntentId)
            .HasConversion(v => v.Value, v => new PaymentIntentId(v))
            .IsRequired();

        b.Property(x => x.PassengerUserId)
            .HasConversion(v => v.Value, v => new UserId(v))
            .IsRequired();

        b.Property(x => x.DeviceId)
            .HasConversion(v => v.Value, v => new DeviceId(v))
            .IsRequired();

        b.Property(x => x.IdempotencyKey).HasMaxLength(128).IsRequired();
        b.HasIndex(x => new { x.PassengerUserId, x.IdempotencyKey }).IsUnique();

        b.Property(x => x.Status).IsRequired();
        b.Property(x => x.CreatedAt).IsRequired();
        b.Property(x => x.CompletedAt);
        b.Property(x => x.FailureReason).HasMaxLength(512);

        b.Property(x => x.DebitLedgerEntryId)
            .HasConversion(
                v => v == null ? (Guid?)null : v.Value.Value,
                v => v == null ? null : new LedgerEntryId(v.Value))
            .IsRequired(false);

        b.Property(x => x.CreditLedgerEntryId)
            .HasConversion(
                v => v == null ? (Guid?)null : v.Value.Value,
                v => v == null ? null : new LedgerEntryId(v.Value))
            .IsRequired(false);
    }
}

