using System.Globalization;

namespace Snip.Miller.Verbs.Contracts;

/// <summary>Reads the numbers a verb's flags take, as Go's <c>strconv</c> does.</summary>
internal static class GoNumberText
{
    private const NumberStyles FloatStyle = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent;

    private static readonly Dictionary<string, double> SpecialFloats = new(StringComparer.OrdinalIgnoreCase)
    {
        ["nan"] = double.NaN,
        ["inf"] = double.PositiveInfinity,
        ["+inf"] = double.PositiveInfinity,
        ["-inf"] = double.NegativeInfinity,
        ["infinity"] = double.PositiveInfinity,
        ["+infinity"] = double.PositiveInfinity,
        ["-infinity"] = double.NegativeInfinity,
    };

    /// <summary>Reads a decimal int with an optional sign, as <c>strconv.ParseInt(text, 10, 64)</c>.</summary>
    /// <param name="text">The text.</param>
    /// <param name="number">The int.</param>
    /// <returns>Whether the text is one.</returns>
    public static bool TryParseInt(string text, out long number) =>
        long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out number);

    /// <summary>
    /// Reads a float as <c>strconv.ParseFloat(text, 64)</c>: decimal, with an exponent or not, <c>inf</c> and
    /// <c>infinity</c> with an optional sign, and <c>nan</c> without one; a number too large is refused. Go's
    /// hexadecimal floats (<c>0x1p-2</c>) are refused too, which Go reads.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="number">The float.</param>
    /// <returns>Whether the text is one.</returns>
    public static bool TryParseFloat(string text, out double number) =>
        SpecialFloats.TryGetValue(text, out number)
        || (double.TryParse(text, FloatStyle, CultureInfo.InvariantCulture, out number) && double.IsFinite(number));
}
