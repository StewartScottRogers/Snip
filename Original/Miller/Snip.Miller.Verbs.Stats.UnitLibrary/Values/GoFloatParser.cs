using System.Globalization;

namespace Snip.Miller.Verbs.Stats.Values;

/// <summary>
/// Reads a float as Miller's <c>lib.TryFloatFromString</c> does with Go's <c>strconv.ParseFloat</c>:
/// decimal and exponent forms with an optional sign, <c>inf</c>, <c>infinity</c> and <c>nan</c> in
/// any letter case, no underscores, no spaces, and nothing out of range.
/// </summary>
internal static class GoFloatParser
{
    private const NumberStyles DecimalStyle = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent;

    /// <summary>Tries to read a float.</summary>
    /// <param name="text">The text.</param>
    /// <param name="value">The float read.</param>
    /// <returns><see langword="true"/> when the text is a float.</returns>
    public static bool TryParse(string text, out double value)
    {
        string unsigned = text.TrimStart('+', '-');
        bool negative = text.StartsWith('-');
        if (text.Length - unsigned.Length <= 1 && TryParseSpecial(unsigned, out double special))
        {
            value = negative ? -special : special;
            return true;
        }

        value = 0;
        return !text.Contains('_', StringComparison.Ordinal)
            && double.TryParse(text, DecimalStyle, CultureInfo.InvariantCulture, out value)
            && double.IsFinite(value);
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
