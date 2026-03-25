using NFCPay.Domain.Enums;
using NFCPay.Domain.Ids;
using NFCPay.Domain.Primitives;
using NFCPay.Domain.ValueObjects;

namespace NFCPay.Domain.Entities;

public sealed class Settlement : Entity<SettlementId>
{
    private Settlement()
    {
    }

    public Settlement(SettlementId id, MerchantId merchantId, Money amount, SettlementStatus status, DateTimeOffset createdAt) : base(id)
    {
        MerchantId = merchantId;
        Amount = amount;
        Status = status;
        CreatedAt = createdAt;
    }

    public MerchantId MerchantId { get; private set; }
    public Money Amount { get; private set; }
    public SettlementStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
}

