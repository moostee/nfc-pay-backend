using NFCPay.Domain.Primitives;

namespace NFCPay.Domain.ValueObjects;

public sealed record Money
{
    private Money()
    {
    }

    public Money(decimal amount, Currency currency)
    {
        Amount = amount;
        Currency = currency;
    }

    public decimal Amount { get; private set; }
    public Currency Currency { get; private set; } = default!;

    public static Money Of(decimal amount, Currency currency)
    {
        if (amount < 0)
        {
            throw new DomainException("Money amount cannot be negative.");
        }

        return new Money(decimal.Round(amount, 2, MidpointRounding.AwayFromZero), currency);
    }

    public override string ToString() => $"{Currency} {Amount:0.00}";
}

