using System.Text.Json;
using System.Text.Json.Serialization;
using NFCPay.Domain.ValueObjects;

namespace NFCPay.Application.Models;

public sealed record IntentTokenPayload(
    [property: JsonPropertyName("kid")] string KeyId,
    [property: JsonPropertyName("nonce")] string Nonce,
    [property: JsonPropertyName("exp")] long ExpiresAtUnixSeconds,
    [property: JsonPropertyName("merchantId")] Guid MerchantId,
    [property: JsonPropertyName("amount")] decimal Amount,
    [property: JsonPropertyName("currency")] string Currency);

public sealed record SignedIntentToken(string PayloadBase64Url, string SignatureBase64Url)
{
    public override string ToString() => $"{PayloadBase64Url}.{SignatureBase64Url}";

    public static bool TryParse(string token, out SignedIntentToken? parsed)
    {
        parsed = null;
        if (string.IsNullOrWhiteSpace(token)) return false;
        var parts = token.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length != 2) return false;
        parsed = new SignedIntentToken(parts[0], parts[1]);
        return true;
    }
}

public static class IntentTokenCodec
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = null,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static string EncodePayload(IntentTokenPayload payload)
    {
        var json = JsonSerializer.Serialize(payload, JsonOptions);
        return Base64UrlEncode(System.Text.Encoding.UTF8.GetBytes(json));
    }

    public static IntentTokenPayload DecodePayload(string payloadBase64Url)
    {
        var json = System.Text.Encoding.UTF8.GetString(Base64UrlDecode(payloadBase64Url));
        return JsonSerializer.Deserialize<IntentTokenPayload>(json, JsonOptions)
               ?? throw new InvalidOperationException("Invalid payload JSON.");
    }

    public static Money ToMoney(IntentTokenPayload payload)
        => Money.Of(payload.Amount, Currency.From(payload.Currency));

    public static long ToUnixSeconds(DateTimeOffset dto) => dto.ToUnixTimeSeconds();

    private static string Base64UrlEncode(byte[] bytes)
        => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] Base64UrlDecode(string base64Url)
    {
        var s = base64Url.Replace('-', '+').Replace('_', '/');
        switch (s.Length % 4)
        {
            case 2: s += "=="; break;
            case 3: s += "="; break;
        }

        return Convert.FromBase64String(s);
    }
}

