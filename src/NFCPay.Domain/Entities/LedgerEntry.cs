using NFCPay.Domain.Enums;
using NFCPay.Domain.Ids;
using NFCPay.Domain.Primitives;
using NFCPay.Domain.ValueObjects;

namespace NFCPay.Domain.Entities;

public sealed class LedgerEntry : Entity<LedgerEntryId>
{
    private LedgerEntry()
    {
    }

    public LedgerEntry(
        LedgerEntryId id,
        WalletId walletId,
        LedgerEntryType entryType,
        Money money,
        string referenceType,
        Guid referenceId,
        DateTimeOffset createdAt) : base(id)
    {
        if (money.Amount <= 0)
        {
            throw new DomainException("Ledger entry amount must be positive.");
        }

        WalletId = walletId;
        EntryType = entryType;
        Money = money;
        ReferenceType = referenceType;
        ReferenceId = referenceId;
        CreatedAt = createdAt;
    }

    public WalletId WalletId { get; private set; }
    public LedgerEntryType EntryType { get; private set; }
    public Money Money { get; private set; }

    /// <summary>
    /// e.g. "payment_attempt", "refund"
    /// </summary>
    public string ReferenceType { get; private set; }
    public Guid ReferenceId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
}

