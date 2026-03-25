namespace NFCPay.Application.Abstractions;

public interface IReplayProtector
{
    /// <summary>
    /// Reserve a nonce for execution (single-use semantics). Returns false if already used.
    /// </summary>
    Task<bool> TryMarkUsedAsync(string nonce, TimeSpan ttl, CancellationToken ct);
}

