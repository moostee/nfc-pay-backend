using NFCPay.Domain.Enums;
using NFCPay.Domain.Ids;
using NFCPay.Domain.Primitives;
using NFCPay.Domain.ValueObjects;

namespace NFCPay.Domain.Entities;

public sealed class PaymentIntent : Entity<PaymentIntentId>
{
    private PaymentIntent()
    {
    }

    public PaymentIntent(
        PaymentIntentId id,
        MerchantId merchantId,
        Money amount,
        string nonce,
        DateTimeOffset expiresAt,
        DateTimeOffset createdAt) : base(id)
    {
        if (amount.Amount <= 0)
        {
            throw new DomainException("PaymentIntent amount must be positive.");
        }

        if (expiresAt <= createdAt)
        {
            throw new DomainException("PaymentIntent expiresAt must be after createdAt.");
        }

        MerchantId = merchantId;
        Amount = amount;
        Nonce = nonce;
        ExpiresAt = expiresAt;
        CreatedAt = createdAt;
        Status = PaymentIntentStatus.Created;
    }

    public MerchantId MerchantId { get; private set; }
    public Money Amount { get; private set; }

    /// <summary>
    /// Random unique nonce used in the signed token. Uniqueness is enforced at DB level.
    /// </summary>
    public string Nonce { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public PaymentIntentStatus Status { get; private set; }
    public DateTimeOffset? PaidAt { get; private set; }

    public void MarkPaid(DateTimeOffset now)
    {
        EnsureNotExpired(now);
        if (Status == PaymentIntentStatus.Paid)
        {
            return;
        }

        if (Status is PaymentIntentStatus.Cancelled or PaymentIntentStatus.Expired)
        {
            throw new DomainException($"Cannot pay an intent in status {Status}.");
        }

        Status = PaymentIntentStatus.Paid;
        PaidAt = now;
    }

    public void EnsureNotExpired(DateTimeOffset now)
    {
        if (Status == PaymentIntentStatus.Expired)
        {
            throw new DomainException("PaymentIntent is expired.");
        }

        if (now >= ExpiresAt)
        {
            Status = PaymentIntentStatus.Expired;
            throw new DomainException("PaymentIntent is expired.");
        }
    }
}

