using System.Numerics;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Table;

/// <summary>
/// A cast value as a dictionary key that is equal to another exactly when Python's <c>==</c> (and so a
/// <c>dict</c> or <c>set</c> lookup) finds them equal: <c>Decimal('1.0') == Decimal('1') == True</c>, a date never
/// equals a datetime, a naive datetime never equals an aware one, aware datetimes compare in UTC, and a NaN equals
/// nothing (its hash is its identity).
/// </summary>
public static class PythonEqualityKey
{
    private static readonly object None = new();

    /// <summary>The key for <paramref name="value"/>.</summary>
    /// <param name="value">A cast value, or <see langword="null"/> for <c>None</c>.</param>
    /// <returns>The key.</returns>
    public static object For(object? value) => value switch
    {
        null => None,
        bool flag => NumberKey.Of(flag ? "1" : "0", BigInteger.Zero, negative: false),
        PythonDecimal number => ForDecimal(number),
        PythonDateTime dateTime => ForDateTime(dateTime),
        _ => value,
    };

    private static object ForDateTime(PythonDateTime dateTime) =>
        dateTime.UtcOffset is TimeSpan offset ? new AwareDateTimeKey(dateTime.Value - offset) : new NaiveDateTimeKey(dateTime.Value);

    private static object ForDecimal(PythonDecimal number) => number.Kind switch
    {
        PythonDecimalKind.Finite => NumberKey.Of(number.Coefficient, number.Exponent, number.IsNegative),
        PythonDecimalKind.Infinity => new NumberKey(number.IsNegative, "Infinity", BigInteger.Zero),
        _ => new object(),
    };

    /// <summary>A finite number with its trailing zeroes moved into the exponent, or an infinity.</summary>
    private sealed record NumberKey(bool Negative, string Coefficient, BigInteger Exponent)
    {
        public static NumberKey Of(string coefficient, BigInteger exponent, bool negative)
        {
            string digits = coefficient.TrimEnd('0');
            return digits.Length == 0
                ? new NumberKey(false, "0", BigInteger.Zero)
                : new NumberKey(negative, digits, exponent + coefficient.Length - digits.Length);
        }
    }

    private sealed record NaiveDateTimeKey(DateTime Value);

    private sealed record AwareDateTimeKey(DateTime UtcValue);
}
