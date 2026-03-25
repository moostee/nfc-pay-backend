using NFCPay.Domain.Ids;
using NFCPay.Domain.Primitives;

namespace NFCPay.Domain.Entities;

public sealed class Device : Entity<DeviceId>
{
    private Device()
    {
    }

    public Device(
        DeviceId id,
        UserId userId,
        DateTimeOffset boundAt,
        string platform,
        string appVersion,
        string? devicePublicKey = null) : base(id)
    {
        UserId = userId;
        BoundAt = boundAt;
        Platform = platform;
        AppVersion = appVersion;
        DevicePublicKey = devicePublicKey;
    }

    public UserId UserId { get; private set; }
    public DateTimeOffset BoundAt { get; private set; }

    public string Platform { get; private set; }
    public string AppVersion { get; private set; }

    public string? DevicePublicKey { get; private set; }
}

