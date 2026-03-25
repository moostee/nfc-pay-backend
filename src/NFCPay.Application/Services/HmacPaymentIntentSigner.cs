using System.Security.Cryptography;
using NFCPay.Application.Abstractions;

namespace NFCPay.Application.Services;

public sealed class HmacPaymentIntentSigner : IPaymentIntentSigner
{
    private readonly IReadOnlyDictionary<string, byte[]> _keysById;

    public HmacPaymentIntentSigner(IReadOnlyDictionary<string, byte[]> keysById)
    {
        _keysById = keysById;
    }

    public string Sign(string payloadBase64Url, string keyId)
    {
        if (!_keysById.TryGetValue(keyId, out var key))
        {
            throw new InvalidOperationException($"Unknown signing key id '{keyId}'.");
        }

        var mac = HMACSHA256.HashData(key, System.Text.Encoding.UTF8.GetBytes(payloadBase64Url));
        return Base64UrlEncode(mac);
    }

    public bool Verify(string payloadBase64Url, string signatureBase64Url, string keyId)
    {
        if (!_keysById.TryGetValue(keyId, out var key))
        {
            return false;
        }

        byte[] actual;
        try
        {
            actual = Base64UrlDecode(signatureBase64Url);
        }
        catch
        {
            return false;
        }

        var expected = HMACSHA256.HashData(key, System.Text.Encoding.UTF8.GetBytes(payloadBase64Url));
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }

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

