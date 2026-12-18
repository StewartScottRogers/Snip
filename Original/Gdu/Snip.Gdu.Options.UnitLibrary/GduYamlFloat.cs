using System.Globalization;

namespace Snip.Gdu.Options;

/// <summary>
/// yaml.v3's resolution of a plain scalar (underscores already removed) to <c>!!float</c>: a
/// decimal such as <c>1.5</c>, <c>.5</c>, <c>1.</c> or <c>-2e3</c>, or <c>.inf</c> and <c>.nan</c>
/// in their three spellings.
/// </summary>
internal static class GduYamlFloat
{
    private static readonly Dictionary<string, double> Specials = new(StringComparer.Ordinal)
    {
        [".inf"] = double.PositiveInfinity,
        [".Inf"] = double.PositiveInfinity,
        [".INF"] = double.PositiveInfinity,
        ["+.inf"] = double.PositiveInfinity,
        ["+.Inf"] = double.PositiveInfinity,
        ["+.INF"] = double.PositiveInfinity,
        ["-.inf"] = double.NegativeInfinity,
        ["-.Inf"] = double.NegativeInfinity,
        ["-.INF"] = double.NegativeInfinity,
        [".nan"] = double.NaN,
        [".NaN"] = double.NaN,
        [".NAN"] = double.NaN,
    };

    /// <summary>Reads <paramref name="text"/> as a float; returns false when it does not resolve to one.</summary>
    public static bool TryParse(string text, out double value)
    {
        if (Specials.TryGetValue(text, out value))
        {
            return true;
        }

        // Go's ParseFloat fails on a decimal too large for a float64, which then stays a string.
        value = IsDecimal(text) ? double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture) : double.NaN;
        return double.IsFinite(value);
    }

    // [-+]?(\.[0-9]+|[0-9]+(\.[0-9]*)?)([eE][-+]?[0-9]+)?
    private static bool IsDecimal(string text)
    {
        int position = SkipSign(text, 0);
        int integerDigits = CountDigits(text, position);
        position += integerDigits;
        bool point = position < text.Length && text[position] == '.';
        position += point ? 1 : 0;
        int fractionDigits = CountDigits(text, position);
        position += fractionDigits;
        bool mantissa = integerDigits > 0 || fractionDigits > 0;
        return mantissa && ExponentEnd(text, position) == text.Length;
    }

    /// <summary>Returns where an optional <c>[eE][-+]?[0-9]+</c> at <paramref name="position"/> ends, or -1 when one starts but is cut short.</summary>
    private static int ExponentEnd(string text, int position)
    {
        if (position >= text.Length || text[position] is not ('e' or 'E'))
        {
            return position;
        }

        int digitsStart = SkipSign(text, position + 1);
        int digits = CountDigits(text, digitsStart);
        return digits > 0 ? digitsStart + digits : -1;
    }

    private static int SkipSign(string text, int position) =>
        position < text.Length && text[position] is '-' or '+' ? position + 1 : position;

    private static int CountDigits(string text, int position)
    {
        int end = position;
        while (end < text.Length && char.IsAsciiDigit(text[end]))
        {
            end++;
        }

        return end - position;
    }
}
