namespace NFCPay.Application.Models;

public static class ErrorCodes
{
    public const string Validation = "validation_error";
    public const string Unauthorized = "unauthorized";
    public const string Forbidden = "forbidden";
    public const string NotFound = "not_found";
    public const string Conflict = "conflict";
    public const string Replay = "replay_detected";
    public const string IdempotencyKeyMissing = "idempotency_key_missing";
    public const string InsufficientFunds = "insufficient_funds";
    public const string TokenInvalid = "token_invalid";
    public const string TokenExpired = "token_expired";
    public const string Internal = "internal_error";
}

public sealed record ApiError(string Code, string Message, string? Detail = null);

