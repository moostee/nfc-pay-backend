using System.Collections.Concurrent;
using NFCPay.Application.Abstractions;

namespace NFCPay.Infrastructure.Stores;

public sealed class InMemoryReplayProtector : IReplayProtector
{
    private readonly ConcurrentDictionary<string, DateTimeOffset> _used = new(StringComparer.Ordinal);

    public Task<bool> TryMarkUsedAsync(string nonce, TimeSpan ttl, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var now = DateTimeOffset.UtcNow;
        Cleanup(now);
        var expiresAt = now.Add(ttl);
        var ok = _used.TryAdd(nonce, expiresAt);
        return Task.FromResult(ok);
    }

    private void Cleanup(DateTimeOffset now)
    {
        foreach (var kv in _used)
        {
            if (kv.Value <= now)
            {
                _used.TryRemove(kv.Key, out _);
            }
        }
    }
}

