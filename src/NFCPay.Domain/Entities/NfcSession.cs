using System.Security.Cryptography;
using System.Text;
using NFCPay.Domain.Enums;
using NFCPay.Domain.Ids;
using NFCPay.Domain.Primitives;

namespace NFCPay.Domain.Entities;

public sealed class NfcSession : Entity<NfcSessionId>
{
    private NfcSession()
    {
    }

    public NfcSession(
        NfcSessionId id,
        SessionType sessionType,
        string tokenHash,
        DeviceId? passengerDeviceId,
        DateTimeOffset createdAt) : base(id)
    {
        SessionType = sessionType;
        TokenHash = tokenHash;
        PassengerDeviceId = passengerDeviceId;
        CreatedAt = createdAt;
    }

    public SessionType SessionType { get; private set; }
    public string TokenHash { get; private set; }
    public DeviceId? PassengerDeviceId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public static string HashToken(string token)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token ?? string.Empty));
        return Convert.ToHexString(bytes);
    }
}

