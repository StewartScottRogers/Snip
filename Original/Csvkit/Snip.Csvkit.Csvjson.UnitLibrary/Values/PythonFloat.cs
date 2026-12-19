using System.Globalization;
using System.Text.RegularExpressions;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Csvjson.Values;

/// <summary>
/// CPython 3.14's <c>float(str)</c> and <c>repr(float)</c> (<c>Objects/floatobject.c</c>, <c>Python/pystrtod.c</c>):
/// csvjson reads a latitude and longitude with the first, and <c>json.dump</c> writes every float with the second.
/// The same translation as <c>Snip.Csvkit.Agate</c>'s internal <c>PythonFloat</c>, which this library cannot reach.
/// </summary>
internal static class PythonFloat
{
    private static readonly Regex SpecialValue = new(@"^(?<sign>[+-]?)(?<name>inf|infinity|nan)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex DecimalLiteral = new(@"^[+-]?(?:[0-9](?:_?[0-9])*(?:\.(?:[0-9](?:_?[0-9])*)?)?|\.[0-9](?:_?[0-9])*)(?:[eE][+-]?[0-9](?:_?[0-9])*)?$", RegexOptions.CultureInvariant);

    /// <summary>
    /// Converts <paramref name="text"/> as <c>float(text)</c> does: surrounding whitespace is ignored, digits may be
    /// grouped with single underscores, and <c>inf</c>, <c>infinity</c> and <c>nan</c> are read in any case.
    /// </summary>
    /// <param name="text">The text to convert.</param>
    /// <returns>The value.</returns>
    /// <exception cref="PythonException">The <c>ValueError</c> CPython raises for text that is not a float.</exception>
    public static double Parse(string text)
    {
        string trimmed = text.Trim();
        Match special = SpecialValue.Match(trimmed);
        if (special.Success)
        {
            double magnitude = special.Groups["name"].Value.Equals("nan", StringComparison.OrdinalIgnoreCase)
                ? double.NaN
                : double.PositiveInfinity;
            return special.Groups["sign"].Value == "-" ? -magnitude : magnitude;
        }

        if (!DecimalLiteral.IsMatch(trimmed))
        {
            throw new PythonException("ValueError", $"could not convert string to float: {PythonStrings.Repr(text)}");
        }

        return double.Parse(trimmed.Replace("_", string.Empty, StringComparison.Ordinal), NumberStyles.Float, CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Formats <paramref name="value"/> as <c>repr(value)</c> does: the shortest digits that read back to the same
    /// value, positional from 1e-4 up to 1e16 with at least one digit after the point, and in exponent form
    /// (<c>1e+16</c>, <c>1.5e-05</c>) outside that range.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <returns>Python's text for the value.</returns>
    public static string Repr(double value)
    {
        if (!double.IsFinite(value) || value == 0)
        {
            return SpecialRepr(value);
        }

        string sign = double.IsNegative(value) ? "-" : string.Empty;
        (string digits, int exponent) = ShortestDigits(Math.Abs(value));
        return sign + (exponent is >= -4 and < 16 ? Positional(digits, exponent) : Scientific(digits, exponent));
    }

    /// <summary><c>repr</c> of a NaN, an infinity or a zero, which have no significant digits.</summary>
    private static string SpecialRepr(double value)
    {
        if (double.IsNaN(value))
        {
            return "nan";
        }

        string sign = double.IsNegative(value) ? "-" : string.Empty;
        return sign + (double.IsInfinity(value) ? "inf" : "0.0");
    }


    private static (string Digits, int Exponent) ShortestDigits(double magnitude)
    {
        string roundTrip = magnitude.ToString("R", CultureInfo.InvariantCulture);
        int exponentAt = roundTrip.IndexOf('E', StringComparison.Ordinal);
        int exponent = exponentAt < 0 ? 0 : int.Parse(roundTrip[(exponentAt + 1)..], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        string mantissa = exponentAt < 0 ? roundTrip : roundTrip[..exponentAt];
        int point = mantissa.IndexOf('.', StringComparison.Ordinal);
        string integerPart = point < 0 ? mantissa : mantissa[..point];
        string allDigits = integerPart + (point < 0 ? string.Empty : mantissa[(point + 1)..]);
        string significant = allDigits.TrimStart('0');
        int leadingZeros = allDigits.Length - significant.Length;
        return (significant.TrimEnd('0'), integerPart.Length - 1 - leadingZeros + exponent);
    }

    private static string Positional(string digits, int exponent)
    {
        if (exponent < 0)
        {
            return "0." + new string('0', -exponent - 1) + digits;
        }

        string integerPart = digits.Length > exponent ? digits[..(exponent + 1)] : digits.PadRight(exponent + 1, '0');
        string fraction = digits.Length > exponent + 1 ? digits[(exponent + 1)..] : "0";
        return integerPart + "." + fraction;
    }

    private static string Scientific(string digits, int exponent)
    {
        string mantissa = digits.Length == 1 ? digits : digits[..1] + "." + digits[1..];
        string exponentSign = exponent < 0 ? "-" : "+";
        return mantissa + "e" + exponentSign + Math.Abs(exponent).ToString("00", CultureInfo.InvariantCulture);
    }
}
