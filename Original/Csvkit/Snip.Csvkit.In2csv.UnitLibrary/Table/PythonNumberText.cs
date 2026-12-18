using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;

namespace Snip.Csvkit.In2csv.Table;

/// <summary>
/// CPython 3.14's <c>int(text)</c> and <c>float(text)</c> for ASCII text: surrounding whitespace stripped, a sign,
/// single underscores between digits, and for <c>float</c> a fraction, an exponent, <c>inf</c>, <c>infinity</c> and
/// <c>nan</c> in any case.
/// </summary>
internal static class PythonNumberText
{
    private const string Digits = "[0-9](?:_?[0-9])*";

    /// <summary><c>int(text)</c>, or <see langword="null"/> where Python raises <c>ValueError</c>.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The integer, or <see langword="null"/>.</returns>
    public static BigInteger? ParseInteger(string text)
    {
        string stripped = text.Trim();
        return IntegerPattern.IsMatch(stripped)
            ? BigInteger.Parse(stripped.Replace("_", string.Empty, StringComparison.Ordinal), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture)
            : null;
    }

    /// <summary><c>float(text)</c>, or <see langword="null"/> where Python raises <c>ValueError</c>.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The float, or <see langword="null"/>.</returns>
    public static double? ParseFloat(string text)
    {
        string stripped = text.Trim();
        if (!FloatPattern.IsMatch(stripped))
        {
            return null;
        }

        string unsigned = stripped.TrimStart('+', '-');
        double sign = stripped.StartsWith('-') ? -1 : 1;
        return unsigned.ToLowerInvariant() switch
        {
            "inf" or "infinity" => sign * double.PositiveInfinity,
            "nan" => double.NaN,
            _ => double.Parse(stripped.Replace("_", string.Empty, StringComparison.Ordinal), NumberStyles.Float, CultureInfo.InvariantCulture),
        };
    }

    private static readonly Regex IntegerPattern = new("^[+-]?" + Digits + "$", RegexOptions.CultureInvariant);

    private static readonly Regex FloatPattern = new("^[+-]?(?:(?:" + Digits + @"(?:\.(?:" + Digits + @")?)?|\." + Digits + ")(?:[eE][+-]?" + Digits + ")?|inf|infinity|nan)$", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
}
