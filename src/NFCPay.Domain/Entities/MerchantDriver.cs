using NFCPay.Domain.Ids;
using NFCPay.Domain.Primitives;

namespace NFCPay.Domain.Entities;

public sealed class MerchantDriver : Entity<MerchantId>
{
    private MerchantDriver()
    {
    }

    public MerchantDriver(MerchantId id, string displayName, DateTimeOffset createdAt) : base(id)
    {
        DisplayName = displayName;
        CreatedAt = createdAt;
    }

    public string DisplayName { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
}

