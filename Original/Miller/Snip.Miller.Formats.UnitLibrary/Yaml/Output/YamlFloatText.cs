using System.Globalization;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Yaml.Output;

/// <summary>
/// Writes a float as mlr's YAML library does: Go's <c>strconv.FormatFloat(f, 'g', -1, 64)</c>, so with an exponent below
/// 0.0001 and from 1000000 (<c>1e+06</c>), and <c>.inf</c>, <c>-.inf</c> and <c>.nan</c>.
/// </summary>
internal static class YamlFloatText
{
    private const int LowestFixedExponent = -4;
    private const int LowestLargeExponent = 6;

    /// <summary>Gives a float's text.</summary>
    /// <param name="value">The float.</param>
    /// <returns>The shortest digits that read back as the same float.</returns>
    public static string Of(double value)
    {
        if (!double.IsFinite(value))
        {
            return double.IsNaN(value) ? ".nan" : value > 0 ? ".inf" : "-.inf";
        }

        double magnitude = Math.Abs(value);
        string text = MillerNumberFormatter.FormatFloat(magnitude);
        return (double.IsNegative(value) ? "-" : string.Empty) + (magnitude == 0 ? text : InShorterNotation(text));
    }

    private static string InShorterNotation(string fixedText)
    {
        string digits = fixedText.Replace(".", string.Empty, StringComparison.Ordinal).Trim('0');
        int exponent = ExponentOf(fixedText, digits[0]);
        if (exponent is >= LowestFixedExponent and < LowestLargeExponent)
        {
            return fixedText;
        }

        string fraction = digits.Length == 1 ? string.Empty : "." + digits[1..];
        return string.Create(CultureInfo.InvariantCulture, $"{digits[0]}{fraction}e{(exponent < 0 ? '-' : '+')}{Math.Abs(exponent):00}");
    }

    private static int ExponentOf(string fixedText, char firstDigit)
    {
        int pointAt = fixedText.IndexOf('.', StringComparison.Ordinal);
        int integerDigits = pointAt < 0 ? fixedText.Length : pointAt;
        int firstDigitAt = fixedText.IndexOf(firstDigit, StringComparison.Ordinal);
        return firstDigitAt < integerDigits ? integerDigits - 1 : integerDigits - firstDigitAt;
    }
}
