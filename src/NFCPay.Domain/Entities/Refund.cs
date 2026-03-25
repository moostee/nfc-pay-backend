using NFCPay.Domain.Enums;
using NFCPay.Domain.Ids;
using NFCPay.Domain.Primitives;
using NFCPay.Domain.ValueObjects;

namespace NFCPay.Domain.Entities;

public sealed class Refund : Entity<RefundId>
{
    private Refund()
    {
    }

    public Refund(RefundId id, PaymentAttemptId paymentAttemptId, Money amount, DateTimeOffset createdAt) : base(id)
    {
        PaymentAttemptId = paymentAttemptId;
        Amount = amount;
        CreatedAt = createdAt;
        Status = RefundStatus.Pending;
    }

    public PaymentAttemptId PaymentAttemptId { get; private set; }
    public Money Amount { get; private set; }
    public RefundStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
}

