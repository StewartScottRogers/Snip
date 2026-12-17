using System.Globalization;
using System.Text;

namespace Snip.Miller.Dsl.Functions.ConversionFunctions;

/// <summary>
/// Go's <c>strconv.FormatFloat</c> for a finite, non-negative float in the <c>e</c>, <c>E</c>, <c>f</c>,
/// <c>g</c> and <c>G</c> formats: a precision of -1 (only <c>g</c> and <c>G</c> get one) means the shortest digits that read back exactly.
/// </summary>
internal static class GoFloatText
{
    /// <summary>Formats <paramref name="magnitude"/>.</summary>
    /// <param name="magnitude">A finite, non-negative float.</param>
    /// <param name="format">One of <c>e</c>, <c>E</c>, <c>f</c>, <c>g</c>, <c>G</c>.</param>
    /// <param name="precision">Digits after the point (<c>e</c>, <c>f</c>) or significant digits (<c>g</c>); -1 for the shortest.</param>
    /// <returns>The text, without a sign.</returns>
    public static string Format(double magnitude, char format, int precision)
    {
        if (precision < 0)
        {
            GoDecimalDigits shortest = GoDecimalDigits.Shortest(magnitude);
            return FormatGeneral(shortest, shortest.Digits.Length, format, exponentPrecision: 6);
        }

        GoDecimalDigits exact = GoDecimalDigits.Exact(magnitude);
        return format switch
        {
            'f' => FormatFixed(exact.Round(exact.PointPosition + precision), precision),
            'e' or 'E' => FormatExponent(exact.Round(precision + 1), precision, format),
            _ => FormatGeneralRounded(exact.Round(Math.Max(precision, 1)), Math.Max(precision, 1), format),
        };
    }

    /// <summary>Go's precision for choosing <c>%e</c>: the precision, or the digit count when it is smaller and the digits are all before the point.</summary>
    private static string FormatGeneralRounded(GoDecimalDigits digits, int precision, char format)
    {
        int count = digits.Digits.Length;
        int exponentPrecision = precision > count && count >= digits.PointPosition ? count : precision;
        return FormatGeneral(digits, precision, format, exponentPrecision);
    }

    /// <summary>Go's <c>%g</c> choice: exponent form when the exponent is below -4 or at least <paramref name="exponentPrecision"/>.</summary>
    private static string FormatGeneral(GoDecimalDigits digits, int precision, char format, int exponentPrecision)
    {
        int count = digits.Digits.Length;
        int exponent = digits.PointPosition - 1;
        if (exponent < -4 || exponent >= exponentPrecision)
        {
            return FormatExponent(digits, Math.Min(precision, count) - 1, format == 'g' ? 'e' : 'E');
        }

        int fixedPrecision = precision > digits.PointPosition ? count : precision;
        return FormatFixed(digits, Math.Max(fixedPrecision - digits.PointPosition, 0));
    }

    private static string FormatExponent(GoDecimalDigits digits, int precision, char marker)
    {
        StringBuilder text = new();
        text.Append(digits.Digits.Length == 0 ? '0' : digits.Digits[0]);
        if (precision > 0)
        {
            text.Append('.');
            int available = Math.Min(digits.Digits.Length, precision + 1);
            text.Append(digits.Digits, Math.Min(1, available), Math.Max(available - 1, 0)).Append('0', precision - Math.Max(available - 1, 0));
        }

        int exponent = digits.Digits.Length == 0 ? 0 : digits.PointPosition - 1;
        return text.Append(marker).Append(exponent < 0 ? '-' : '+')
            .Append(Math.Abs(exponent).ToString("00", CultureInfo.InvariantCulture)).ToString();
    }

    private static string FormatFixed(GoDecimalDigits digits, int precision)
    {
        StringBuilder text = new();
        if (digits.PointPosition > 0)
        {
            int available = Math.Min(digits.Digits.Length, digits.PointPosition);
            text.Append(digits.Digits, 0, available).Append('0', digits.PointPosition - available);
        }
        else
        {
            text.Append('0');
        }

        if (precision > 0)
        {
            text.Append('.');
            for (int place = 0; place < precision; place++)
            {
                int index = digits.PointPosition + place;
                text.Append(index >= 0 && index < digits.Digits.Length ? digits.Digits[index] : '0');
            }
        }

        return text.ToString();
    }
}
