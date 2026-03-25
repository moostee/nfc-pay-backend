namespace NFCPay.Domain.ValueObjects;

public sealed record Currency
{
    private Currency()
    {
    }

    public Currency(string code)
    {
        Code = (code ?? string.Empty).Trim().ToUpperInvariant();
        if (Code.Length is < 3 or > 8)
        {
            throw new ArgumentOutOfRangeException(nameof(code), "Currency code must be 3-8 characters.");
        }
    }

    public string Code { get; private set; } = default!;

    public static Currency From(string code) => new(code);

    public override string ToString() => Code;
}

