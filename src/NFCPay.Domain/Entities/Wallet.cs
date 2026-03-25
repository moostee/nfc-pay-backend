using NFCPay.Domain.Ids;
using NFCPay.Domain.Primitives;
using NFCPay.Domain.ValueObjects;

namespace NFCPay.Domain.Entities;

public sealed class Wallet : Entity<WalletId>
{
    private Wallet()
    {
    }

    public Wallet(WalletId id, string ownerType, Guid ownerId, Currency currency, DateTimeOffset createdAt) : base(id)
    {
        OwnerType = ownerType;
        OwnerId = ownerId;
        Currency = currency;
        CreatedAt = createdAt;
    }

    /// <summary>
    /// "user" or "merchant" (kept as string for MVP flexibility).
    /// </summary>
    public string OwnerType { get; private set; }

    public Guid OwnerId { get; private set; }
    public Currency Currency { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
}

