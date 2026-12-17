using SeniorLab.Domain.Abstractions;

namespace SeniorLab.Domain.Orders;

public sealed class Money : ValueObject
{
    private static readonly HashSet<string> SupportedCurrencies = ["BRL", "USD", "EUR"];

    private Money(decimal amount, string currency)
    {
        Amount = Math.Round(amount, 2, MidpointRounding.AwayFromZero);
        Currency = currency;
    }

    public decimal Amount { get; }
    public string Currency { get; }

    public static Result<Money> Create(decimal amount, string currency)
    {
        if (amount < 0)
            return Result.Failure<Money>(Error.Validation("Money.NegativeAmount", "Valor monetário não pode ser negativo."));

        var normalized = currency?.Trim().ToUpperInvariant() ?? string.Empty;
        if (!SupportedCurrencies.Contains(normalized))
            return Result.Failure<Money>(Error.Validation("Money.InvalidCurrency", $"Moeda '{currency}' não suportada. Use BRL, USD ou EUR."));

        return Result.Success(new Money(amount, normalized));
    }

    public static Money Zero(string currency = "BRL") => new(0m, currency);

    public Money Add(Money other)
    {
        if (Currency != other.Currency)
            throw new InvalidOperationException($"Cannot add {Currency} and {other.Currency}.");

        return new Money(Amount + other.Amount, Currency);
    }

    public Money Multiply(int quantity) => new(Amount * quantity, Currency);

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Amount;
        yield return Currency;
    }
}
