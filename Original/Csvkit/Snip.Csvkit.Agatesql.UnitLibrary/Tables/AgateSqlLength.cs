using System.Globalization;
using System.Numerics;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agatesql.Tables;

/// <summary>
/// A text column length as <c>make_sql_table</c> computes it (table.py line 200): a <c>Decimal</c>, the product of
/// <c>MaxLength</c> and <c>Decimal(col_len_multiplier)</c> in the default context, or the <c>int</c>
/// <c>min_col_len</c> (line 210). <see cref="Decimal"/> is the value whose <c>str()</c> SQLAlchemy writes;
/// <see cref="Value"/> is its exact integer value, for the comparisons agate-sql makes.
/// </summary>
/// <param name="Decimal">The value as a Python decimal.</param>
/// <param name="Value">The exact value.</param>
internal sealed record AgateSqlLength(PythonDecimal Decimal, BigInteger Value)
{
    /// <summary>Python's <c>decimal.getcontext().prec</c>, 28.</summary>
    private const int ContextPrecision = 28;

    /// <summary>
    /// Ports <c>Decimal.__mul__</c> of two integral decimals in the default context: the exact product rounded to 28
    /// digits half to even (<c>_fix</c>), negative zero when the multiplier is negative and the length zero.
    /// </summary>
    /// <param name="maxLength">The <c>MaxLength</c>, at least zero.</param>
    /// <param name="multiplier">The <c>--col-len-multiplier</c>.</param>
    /// <returns>The product.</returns>
    public static AgateSqlLength Multiply(BigInteger maxLength, BigInteger multiplier)
    {
        BigInteger product = maxLength * multiplier;
        string sign = multiplier.Sign < 0 ? "-" : string.Empty;
        string digits = BigInteger.Abs(product).ToString(CultureInfo.InvariantCulture);
        if (digits.Length <= ContextPrecision)
        {
            return new AgateSqlLength(PythonDecimal.Parse(sign + digits), product);
        }

        BigInteger kept = BigInteger.Parse(digits[..ContextPrecision], CultureInfo.InvariantCulture);
        int exponent = digits.Length - ContextPrecision;
        if (RoundsUp(digits[ContextPrecision..], kept.IsEven))
        {
            kept++;
        }

        string coefficient = kept.ToString(CultureInfo.InvariantCulture);
        if (coefficient.Length > ContextPrecision)
        {
            coefficient = coefficient[..ContextPrecision];
            exponent++;
        }

        BigInteger value = BigInteger.Parse(coefficient, CultureInfo.InvariantCulture) * BigInteger.Pow(10, exponent) * (multiplier.Sign < 0 ? -1 : 1);
        return new AgateSqlLength(PythonDecimal.Parse(string.Create(CultureInfo.InvariantCulture, $"{sign}{coefficient}E{exponent}")), value);
    }

    /// <summary>The <c>int</c> <c>min_col_len</c>, whose <c>str()</c> is the decimal's.</summary>
    /// <param name="value">The minimum.</param>
    /// <returns>The length.</returns>
    public static AgateSqlLength FromInteger(BigInteger value) =>
        new(PythonDecimal.Parse(value.ToString(CultureInfo.InvariantCulture)), value);

    /// <summary><c>ROUND_HALF_EVEN</c>: up past half, down below it, and at exactly half up only from an odd digit.</summary>
    private static bool RoundsUp(string dropped, bool keptIsEven) => dropped[0] switch
    {
        > '5' => true,
        < '5' => false,
        _ => dropped.AsSpan(1).ContainsAnyExcept('0') || !keptIsEven,
    };
}
