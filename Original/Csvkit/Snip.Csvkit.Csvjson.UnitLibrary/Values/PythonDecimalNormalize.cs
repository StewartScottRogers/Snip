using System.Globalization;
using System.Numerics;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Csvjson.Values;

/// <summary>
/// <c>str(Decimal.normalize())</c> in the default context (CPython 3.14's <c>Lib/_pydecimal.py</c>,
/// <c>Decimal.normalize</c>), the text agate's <c>to_json</c> keys a number by (agate/table/to_json.py line 70).
/// agate's <c>Number</c> already rounded the value to the context's 28 digits, so only the trailing zeros go.
/// </summary>
internal static class PythonDecimalNormalize
{
    private const int MaxExponent = 999999;

    /// <summary>The normalized decimal's <c>str()</c>: zero as <c>0</c> (keeping its sign), trailing zeros moved into the exponent.</summary>
    /// <param name="number">The decimal.</param>
    /// <returns>Such as <c>1E+2</c> for <c>100</c>, or <c>1.5</c> for <c>1.50</c>.</returns>
    public static string Str(PythonDecimal number)
    {
        ArgumentNullException.ThrowIfNull(number);
        if (number.Kind != PythonDecimalKind.Finite)
        {
            return number.ToString();
        }

        string sign = number.IsNegative ? "-" : string.Empty;
        if (number.Coefficient == "0")
        {
            return sign + "0";
        }

        string coefficient = number.Coefficient;
        BigInteger exponent = number.Exponent;
        while (coefficient.EndsWith('0') && exponent < MaxExponent)
        {
            coefficient = coefficient[..^1];
            exponent++;
        }

        return PythonDecimal.Parse(string.Create(CultureInfo.InvariantCulture, $"{sign}{coefficient}E{exponent}")).ToString();
    }
}
