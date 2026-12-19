using System.Globalization;

namespace Snip.Csvkit.Sql.Functions.Scalar.Printf;

/// <summary>
/// The REAL conversions (<c>printf.html</c>): <c>f</c> fixed point, <c>e</c>/<c>E</c> exponent form, <c>g</c>/<c>G</c>
/// whichever suits (exponent form below 1e-4 or from 10^precision on, trailing zeros dropped). The precision is 6 when
/// omitted, at most 100,000,000. Digits come from <see cref="SqlDecimalDigits"/>: at most 16 significant, 26 with the
/// <c>!</c> flag, rounded half up. Observed, sqlite3 3.50.4: <c>!</c> also drops trailing zeros but keeps one digit after
/// the point (<c>%!f</c> of 1.0 is <c>1.0</c>); <c>#</c> keeps the point (<c>%#.0f</c> of 3.0 is <c>3.</c>) and, for
/// <c>g</c>, the zeros; <c>,</c> groups the whole part; the <c>0</c> flag fills after the sign unless left-aligned;
/// infinity is <c>Inf</c>, but with the <c>0</c> flag it is the number 9e999; negative zero has no sign.
/// </summary>
internal static class SqlPrintfReals
{
    private const int DefaultPrecision = 6;
    private const int MostPrecision = 100_000_000;
    private const int MostDigits = 16;
    private const int MostDigitsAlternateForm2 = 26;
    private static readonly SqlDecimalDigits InfinityDigits = new("9", 1000);

    /// <summary><c>f</c>, <c>e</c>, <c>E</c>, <c>g</c> and <c>G</c>.</summary>
    internal static string Format(SqlPrintfSpecification specification, SqlPrintfArguments arguments)
    {
        double value = arguments.NextReal();
        string sign = value < 0 ? "-" : specification.SignPrefix;
        return double.IsInfinity(value) && !specification.ZeroPad
            ? SqlPrintfPadding.Pad(sign + "Inf", sign.Length + 3, specification)
            : Number(sign, double.IsInfinity(value) ? InfinityDigits : SqlDecimalDigits.Of(Math.Abs(value)), specification);
    }

    private static string Number(string sign, SqlDecimalDigits digits, SqlPrintfSpecification specification)
    {
        string body = Body(digits, specification);
        body = specification.Conversion is 'E' or 'G' ? body.ToUpperInvariant() : body;
        int zeros = specification.ZeroPad && !specification.LeftAlign ? specification.Width - sign.Length - body.Length : 0;
        string text = sign + new string('0', Math.Max(zeros, 0)) + body;
        return SqlPrintfPadding.Pad(text, text.Length, specification);
    }

    private static string Body(SqlDecimalDigits digits, SqlPrintfSpecification specification)
    {
        int precision = Math.Min(specification.Precision ?? DefaultPrecision, MostPrecision);
        int mostDigits = specification.AlternateForm2 ? MostDigitsAlternateForm2 : MostDigits;
        bool trim = specification.AlternateForm2;
        return specification.Conversion switch
        {
            'f' => Fixed(digits.RoundTo(Math.Min(digits.PointPosition + precision, mostDigits)), precision, specification, trim),
            'e' or 'E' => Scientific(digits.RoundTo(Math.Min(precision + 1, mostDigits)), precision, specification, trim),
            _ => General(digits, precision == 0 ? 1 : precision, mostDigits, specification),
        };
    }

    private static string General(SqlDecimalDigits digits, int significant, int mostDigits, SqlPrintfSpecification specification)
    {
        SqlDecimalDigits rounded = digits.RoundTo(Math.Min(significant, mostDigits));
        int exponent = rounded.PointPosition - 1;
        bool trim = !specification.Alternate;
        return exponent < -4 || exponent >= significant
            ? Scientific(rounded, significant - 1, specification, trim)
            : Fixed(rounded, significant - 1 - exponent, specification, trim);
    }

    private static string Fixed(SqlDecimalDigits rounded, int precision, SqlPrintfSpecification specification, bool trim)
    {
        string whole = rounded.PointPosition <= 0 ? "0" : rounded.DigitsFrom(0, rounded.PointPosition);
        whole = specification.Thousands ? SqlPrintfPadding.WithThousands(whole) : whole;
        return whole + PointAndFraction(rounded.DigitsFrom(rounded.PointPosition, precision), specification, trim);
    }

    private static string Scientific(SqlDecimalDigits rounded, int precision, SqlPrintfSpecification specification, bool trim)
    {
        int exponent = rounded.PointPosition - 1;
        return rounded.DigitAt(0) + PointAndFraction(rounded.DigitsFrom(1, precision), specification, trim)
            + (exponent < 0 ? "e-" : "e+") + Math.Abs(exponent).ToString("00", CultureInfo.InvariantCulture);
    }

    private static string PointAndFraction(string fraction, SqlPrintfSpecification specification, bool trim)
    {
        fraction = trim ? fraction.TrimEnd('0') : fraction;
        fraction = specification.AlternateForm2 && fraction.Length == 0 ? "0" : fraction;
        return fraction.Length > 0 || specification.Alternate ? "." + fraction : string.Empty;
    }
}
