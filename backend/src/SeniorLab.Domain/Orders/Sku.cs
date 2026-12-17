using System.Text.RegularExpressions;
using SeniorLab.Domain.Abstractions;

namespace SeniorLab.Domain.Orders;

public sealed partial class Sku : ValueObject
{
    private Sku(string value) => Value = value;

    public string Value { get; }

    public static Result<Sku> Create(string value)
    {
        var normalized = value?.Trim().ToUpperInvariant() ?? string.Empty;
        if (!SkuRegex().IsMatch(normalized))
        {
            return Result.Failure<Sku>(Error.Validation(
                "Sku.InvalidFormat",
                "SKU deve seguir o padrão AAA-0000 (ex: LAB-1001)."));
        }

        return Result.Success(new Sku(normalized));
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    [GeneratedRegex("^[A-Z]{2,5}-[0-9]{3,6}$")]
    private static partial Regex SkuRegex();
}
