using System.Globalization;

namespace Snip.Miller.Verbs.Stats.Values;

/// <summary>
/// Reads a float as Miller's <c>lib.TryFloatFromString</c> does with Go's <c>strconv.ParseFloat</c>:
/// decimal and exponent forms with an optional sign; <c>inf</c> and <c>infinity</c> in any letter
/// case with an optional sign; <c>nan</c> in any letter case without one; no underscores, no
/// spaces, and nothing out of range.
/// </summary>
internal static class GoFloatParser
{
    private const NumberStyles DecimalStyle = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent;

    private static readonly Dictionary<string, double> Specials = new(StringComparer.OrdinalIgnoreCase)
    {
        ["inf"] = double.PositiveInfinity,
        ["+inf"] = double.PositiveInfinity,
        ["-inf"] = double.NegativeInfinity,
        ["infinity"] = double.PositiveInfinity,
        ["+infinity"] = double.PositiveInfinity,
        ["-infinity"] = double.NegativeInfinity,
        ["nan"] = double.NaN,
    };

    /// <summary>Tries to read a float.</summary>
    /// <param name="text">The text.</param>
    /// <param name="value">The float read.</param>
    /// <returns><see langword="true"/> when the text is a float.</returns>
    public static bool TryParse(string text, out double value)
    {
        if (Specials.TryGetValue(text, out value))
        {
            return true;
        }

        return !text.Contains('_', StringComparison.Ordinal)
            && double.TryParse(text, DecimalStyle, CultureInfo.InvariantCulture, out value)
            && double.IsFinite(value);
    }
}
