using System.Collections.Concurrent;
using NFCPay.Application.Abstractions;

namespace NFCPay.Infrastructure.Stores;

public sealed class InMemoryIdempotencyStore : IIdempotencyStore
{
    private sealed record Entry(string ResponseJson, int StatusCode, DateTimeOffset ExpiresAt);

    private readonly ConcurrentDictionary<string, Entry> _store = new(StringComparer.Ordinal);

    public Task<IdempotencyGetResult> TryGetAsync(string scope, string key, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        Cleanup(DateTimeOffset.UtcNow);

        var k = MakeKey(scope, key);
        if (_store.TryGetValue(k, out var entry))
        {
            return Task.FromResult(new IdempotencyGetResult(true, entry.ResponseJson, entry.StatusCode));
        }

        return Task.FromResult(new IdempotencyGetResult(false, null, null));
    }

    public Task StoreAsync(string scope, string key, string responseJson, int statusCode, TimeSpan ttl, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var k = MakeKey(scope, key);
        _store[k] = new Entry(responseJson, statusCode, DateTimeOffset.UtcNow.Add(ttl));
        return Task.CompletedTask;
    }

    private static string MakeKey(string scope, string key) => $"{scope}::{key}";

    private void Cleanup(DateTimeOffset now)
    {
        foreach (var kv in _store)
        {
            if (kv.Value.ExpiresAt <= now)
            {
                _store.TryRemove(kv.Key, out _);
            }
        }
    }
}

