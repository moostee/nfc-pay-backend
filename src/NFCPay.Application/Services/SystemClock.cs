using NFCPay.Application.Abstractions;

namespace NFCPay.Application.Services;

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}

