using System.Globalization;

namespace Snip.Csvkit.Sql.Functions.Scalar.Printf;

/// <summary>
/// The integer conversions (<c>printf.html</c>): <c>d</c> and <c>i</c> signed decimal, <c>u</c> unsigned decimal,
/// <c>x</c>/<c>X</c> hexadecimal, <c>o</c> octal, <c>p</c> upper-case hexadecimal and <c>r</c> an ordinal
/// (<c>1st</c>, <c>22nd</c>, <c>113th</c>). The precision is the least count of digits. Observed, sqlite3 3.50.4: the
/// <c>0</c> flag fills with zeros to the width even with <c>-</c> (<c>%-05d</c> of 42 is <c>00042</c>), counting a sign
/// but not a <c>#</c> prefix (<c>%#08x</c> of 255 is <c>0x000000ff</c>); <c>,</c> groups <c>d</c>, <c>i</c> and <c>u</c>
/// after the zeros (<c>%,08d</c> of 1000 is <c>00,001,000</c>); an unsigned conversion has no sign; <c>%r</c> counts its
/// two suffix letters in the precision and width (<c>%.5r</c> of 2 is <c>002nd</c>).
/// </summary>
internal static class SqlPrintfIntegers
{
    private const int OrdinalSuffixLength = 2;

    /// <summary><c>d</c> and <c>i</c>.</summary>
    internal static string Signed(SqlPrintfSpecification specification, SqlPrintfArguments arguments)
    {
        long value = arguments.NextInteger();
        string sign = SignOf(value, specification);
        string digits = SqlPrintfPadding.ZeroFill(Magnitude(value), LeastDigits(specification, sign.Length));
        digits = specification.Thousands ? SqlPrintfPadding.WithThousands(digits) : digits;
        return SqlPrintfPadding.Pad(sign + digits, sign.Length + digits.Length, specification);
    }

    /// <summary><c>r</c>.</summary>
    internal static string Ordinal(SqlPrintfSpecification specification, SqlPrintfArguments arguments)
    {
        long value = arguments.NextInteger();
        string sign = SignOf(value, specification);
        string magnitude = Magnitude(value);
        string digits = SqlPrintfPadding.ZeroFill(magnitude, LeastDigits(specification, sign.Length) - OrdinalSuffixLength);
        string text = sign + digits + SuffixOf(magnitude);
        return SqlPrintfPadding.Pad(text, text.Length, specification);
    }

    /// <summary><c>u</c>, <c>x</c>, <c>X</c>, <c>o</c> and <c>p</c>: the integer's 64 bits read as unsigned.</summary>
    internal static string Unsigned(SqlPrintfSpecification specification, SqlPrintfArguments arguments)
    {
        ulong value = unchecked((ulong)arguments.NextInteger());
        char conversion = specification.Conversion;
        string digits = SqlPrintfPadding.ZeroFill(DigitsOf(value, conversion), LeastDigits(specification, 0));
        digits = specification.Thousands && conversion == 'u' ? SqlPrintfPadding.WithThousands(digits) : digits;
        string text = (specification.Alternate && value != 0 ? PrefixOf(conversion) : string.Empty) + digits;
        return SqlPrintfPadding.Pad(text, text.Length, specification);
    }

    private static string SignOf(long value, SqlPrintfSpecification specification) => value < 0 ? "-" : specification.SignPrefix;

    private static string Magnitude(long value) =>
        (value < 0 ? (ulong)(-(value + 1)) + 1 : (ulong)value).ToString(CultureInfo.InvariantCulture);

    private static int LeastDigits(SqlPrintfSpecification specification, int signLength) =>
        Math.Max(specification.Precision ?? 0, specification.ZeroPad ? specification.Width - signLength : 0);

    private static string DigitsOf(ulong value, char conversion) => conversion switch
    {
        'u' => value.ToString(CultureInfo.InvariantCulture),
        'x' => value.ToString("x", CultureInfo.InvariantCulture),
        'o' => System.Convert.ToString(unchecked((long)value), 8),
        _ => value.ToString("X", CultureInfo.InvariantCulture),
    };

    // Observed: %#u of 5 is 5, with no prefix.
    private static string PrefixOf(char conversion) => conversion switch
    {
        'X' => "0X",
        'o' => "0",
        'u' => string.Empty,
        _ => "0x",
    };

    private static string SuffixOf(string magnitude)
    {
        int lastTwo = int.Parse(magnitude[Math.Max(magnitude.Length - 2, 0)..], CultureInfo.InvariantCulture);
        return (lastTwo is >= 11 and <= 13 ? 0 : lastTwo % 10) switch
        {
            1 => "st",
            2 => "nd",
            3 => "rd",
            _ => "th",
        };
    }
}
