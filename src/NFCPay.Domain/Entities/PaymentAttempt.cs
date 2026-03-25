using NFCPay.Domain.Enums;
using NFCPay.Domain.Ids;
using NFCPay.Domain.Primitives;

namespace NFCPay.Domain.Entities;

public sealed class PaymentAttempt : Entity<PaymentAttemptId>
{
    private PaymentAttempt()
    {
    }

    public PaymentAttempt(
        PaymentAttemptId id,
        PaymentIntentId intentId,
        UserId passengerUserId,
        DeviceId deviceId,
        string idempotencyKey,
        DateTimeOffset createdAt) : base(id)
    {
        IntentId = intentId;
        PassengerUserId = passengerUserId;
        DeviceId = deviceId;
        IdempotencyKey = idempotencyKey;
        CreatedAt = createdAt;
        Status = PaymentAttemptStatus.Pending;
    }

    public PaymentIntentId IntentId { get; private set; }
    public UserId PassengerUserId { get; private set; }
    public DeviceId DeviceId { get; private set; }

    public string IdempotencyKey { get; private set; }

    public PaymentAttemptStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public string? FailureReason { get; private set; }

    public LedgerEntryId? DebitLedgerEntryId { get; private set; }
    public LedgerEntryId? CreditLedgerEntryId { get; private set; }

    public void MarkSucceeded(DateTimeOffset now, LedgerEntryId debitEntryId, LedgerEntryId creditEntryId)
    {
        if (Status == PaymentAttemptStatus.Succeeded)
        {
            return;
        }

        if (Status != PaymentAttemptStatus.Pending)
        {
            throw new DomainException($"Cannot succeed an attempt in status {Status}.");
        }

        Status = PaymentAttemptStatus.Succeeded;
        CompletedAt = now;
        DebitLedgerEntryId = debitEntryId;
        CreditLedgerEntryId = creditEntryId;
    }

    public void MarkFailed(DateTimeOffset now, string reason)
    {
        if (Status is PaymentAttemptStatus.Succeeded or PaymentAttemptStatus.Rejected)
        {
            throw new DomainException($"Cannot fail an attempt in status {Status}.");
        }

        Status = PaymentAttemptStatus.Failed;
        CompletedAt = now;
        FailureReason = reason;
    }

    public void MarkRejected(DateTimeOffset now, string reason)
    {
        if (Status == PaymentAttemptStatus.Succeeded)
        {
            throw new DomainException("Cannot reject a succeeded attempt.");
        }

        Status = PaymentAttemptStatus.Rejected;
        CompletedAt = now;
        FailureReason = reason;
    }
}

