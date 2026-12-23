using System.Globalization;

namespace Snip.Miller.Verbs.BootstrapCi;

/// <summary>Writes a float as Go's <c>%v</c>, which mlr's messages use and its records do not: the shortest digits, with an exponent below 0.0001 and from 1,000,000 up.</summary>
internal static class GoFloatVerbV
{
    /// <summary>Formats a float.</summary>
    /// <param name="value">The float; not NaN.</param>
    /// <returns>Its text, such as <c>1.5</c>, <c>1e+06</c>, <c>-1e-05</c> or <c>+Inf</c>.</returns>
    public static string Format(double value)
    {
        if (double.IsInfinity(value))
        {
            return value > 0 ? "+Inf" : "-Inf";
        }

        // .NET writes an exponent of two digits or more, as Go does, below 0.0001 and from 1E+15 up.
        string text = value.ToString("R", CultureInfo.InvariantCulture);
        return Math.Abs(value) >= 1e6 && !text.Contains('E', StringComparison.Ordinal)
            ? WithExponent(text)
            : text.Replace('E', 'e');
    }

    private static string WithExponent(string text)
    {
        string sign = text[0] == '-' ? "-" : string.Empty;
        string magnitude = text[sign.Length..];
        int integerDigits = magnitude.Split('.')[0].Length;
        string digits = magnitude.Replace(".", string.Empty, StringComparison.Ordinal).TrimEnd('0');
        string point = digits.Length > 1 ? "." : string.Empty;
        return $"{sign}{digits[0]}{point}{digits[1..]}e+{integerDigits - 1:00}";
    }
}
