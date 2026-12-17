using System.Globalization;

namespace Snip.Miller.Dsl.Functions.HigherOrderFunctions;

/// <summary>
/// Go's <c>strconv.ParseFloat(s, 64)</c> for the decimal forms, which <c>sort</c>'s numerical map-key
/// order tries on each key: an optional sign, digits with an optional point and exponent, or
/// <c>inf</c>, <c>infinity</c> or <c>nan</c> in any case. No whitespace; a finite form out of range fails.
/// </summary>
internal static class GoFloatParser
{
    private const NumberStyles DecimalStyle = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent;

    /// <summary>Parses <paramref name="text"/> as Go does.</summary>
    /// <param name="text">The text.</param>
    /// <param name="value">The float, when it parses.</param>
    /// <returns>Whether it parses.</returns>
    public static bool TryParse(string text, out double value)
    {
        string unsigned = text.TrimStart('+', '-');
        if (text.Length - unsigned.Length <= 1 && TryParseSpecial(unsigned, out value))
        {
            value = text.StartsWith('-') ? -value : value;
            return true;
        }

        return double.TryParse(text, DecimalStyle, CultureInfo.InvariantCulture, out value) && double.IsFinite(value);
    }

    private static bool TryParseSpecial(string unsigned, out double value)
    {
        value = unsigned.ToUpperInvariant() switch
        {
            "INF" or "INFINITY" => double.PositiveInfinity,
            "NAN" => double.NaN,
            _ => 0,
        };
        return value != 0;
    }
}
