namespace NFCPay.Application.Abstractions;

public interface IIdempotencyStore
{
    Task<IdempotencyGetResult> TryGetAsync(string scope, string key, CancellationToken ct);
    Task StoreAsync(string scope, string key, string responseJson, int statusCode, TimeSpan ttl, CancellationToken ct);
}

public sealed record IdempotencyGetResult(bool Found, string? ResponseJson, int? StatusCode);

