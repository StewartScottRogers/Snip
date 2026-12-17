using System.Globalization;

namespace Snip.Miller.Dsl.Functions.ConversionFunctions;

/// <summary>
/// Go's <c>fmt</c> number formatting (<c>fmtInteger</c> and <c>fmtFloat</c>) for one directive, with
/// the thousands grouping that Miller's <c>%_d</c> and <c>%_f</c> get from Go's English message printer.
/// </summary>
internal static class GoNumberDirectives
{
    private static readonly Dictionary<char, int> BaseOfVerb = new() { ['d'] = 10, ['x'] = 16, ['X'] = 16, ['o'] = 8, ['O'] = 8, ['b'] = 2 };

    private static readonly Dictionary<char, string> AlternatePrefixOfVerb = new() { ['b'] = "0b", ['o'] = "0", ['O'] = "0", ['x'] = "0x", ['X'] = "0X" };

    /// <summary>Formats an int with <c>d</c>, <c>x</c>, <c>X</c>, <c>o</c>, <c>O</c> or <c>b</c>.</summary>
    /// <param name="value">The int.</param>
    /// <param name="verb">The verb.</param>
    /// <param name="directive">The flags, width and precision.</param>
    /// <param name="grouped">Whether to group decimal digits in threes with commas.</param>
    /// <returns>The text.</returns>
    public static string FormatInteger(long value, char verb, GoFormatDirective directive, bool grouped)
    {
        bool negative = value < 0;
        ulong magnitude = negative ? unchecked((ulong)-value) : (ulong)value;
        if (directive.Precision == 0 && magnitude == 0)
        {
            return directive.PadWithSpaces(string.Empty);
        }

        string sign = SignOf(negative, directive);
        string digits = Digits(magnitude, verb).PadLeft(MinimumDigits(directive, sign.Length), '0');
        digits = grouped ? Group(digits) : digits;
        return directive.PadWithSpaces(sign + Prefix(verb, directive.Sharp, digits) + digits);
    }

    /// <summary>Formats a float with <c>e</c>, <c>E</c>, <c>f</c>, <c>F</c>, <c>g</c> or <c>G</c>.</summary>
    /// <param name="value">The float.</param>
    /// <param name="verb">The verb.</param>
    /// <param name="directive">The flags, width and precision.</param>
    /// <param name="grouped">Whether to group the integer digits in threes with commas.</param>
    /// <returns>The text.</returns>
    public static string FormatFloat(double value, char verb, GoFormatDirective directive, bool grouped)
    {
        if (!double.IsFinite(value))
        {
            return FormatNonFinite(value, directive);
        }

        string sign = SignOf(double.IsNegative(value), directive);
        string body = ZeroPadded(FloatBody(Math.Abs(value), verb, directive), sign.Length, directive);
        return directive.PadWithSpaces(sign + (grouped ? GroupIntegerPart(body) : body));
    }

    private static string FloatBody(double magnitude, char verb, GoFormatDirective directive)
    {
        char format = verb == 'F' ? 'f' : verb;
        int precision = directive.Precision ?? DefaultPrecision(format);
        string body = GoFloatText.Format(magnitude, format, precision);
        return directive.Sharp ? ApplySharp(body, format, precision) : body;
    }

    private static int DefaultPrecision(char format) => format is 'g' or 'G' ? -1 : 6;

    private static string ZeroPadded(string body, int signLength, GoFormatDirective directive)
    {
        int width = directive.Zero ? directive.Width ?? 0 : 0;
        return body.PadLeft(Math.Max(width - signLength, 0), '0');
    }

    private static string FormatNonFinite(double value, GoFormatDirective directive)
    {
        bool isNaN = double.IsNaN(value);
        string sign = isNaN ? NaNSign(directive) : InfinitySign(value, directive);
        return directive.PadWithSpaces(sign + (isNaN ? "NaN" : "Inf"));
    }

    private static string NaNSign(GoFormatDirective directive) => directive.Plus ? "+" : directive.Space ? " " : string.Empty;

    private static string InfinitySign(double value, GoFormatDirective directive) =>
        value < 0 ? "-" : directive.Space && !directive.Plus ? " " : "+";

    private static string SignOf(bool negative, GoFormatDirective directive) =>
        negative ? "-" : NaNSign(directive);

    private static int MinimumDigits(GoFormatDirective directive, int signLength) =>
        Math.Max(directive.Precision ?? (directive.Zero ? (directive.Width ?? 0) - signLength : 0), 0);

    private static string Digits(ulong magnitude, char verb)
    {
        int numberBase = BaseOfVerb[verb];
        return numberBase switch
        {
            10 => magnitude.ToString(CultureInfo.InvariantCulture),
            16 => magnitude.ToString(verb == 'X' ? "X" : "x", CultureInfo.InvariantCulture),
            _ => Convert.ToString(unchecked((long)magnitude), numberBase),
        };
    }

    /// <summary>Go's alternate forms (<c>0b</c>, a leading <c>0</c>, <c>0x</c>, <c>0X</c>) and the <c>0o</c> that <c>%O</c> always has.</summary>
    private static string Prefix(char verb, bool sharp, string digits)
    {
        string alternate = sharp ? AlternatePrefixOfVerb.GetValueOrDefault(verb, string.Empty) : string.Empty;
        alternate = alternate == "0" && digits[0] == '0' ? string.Empty : alternate;
        return verb == 'O' ? "0o" + alternate : alternate;
    }

    /// <summary>Go's <c>#</c> for floats: always a decimal point, and for <c>g</c> trailing zeros up to the precision (6 when none).</summary>
    private static string ApplySharp(string body, char format, int precision)
    {
        int exponentAt = body.IndexOfAny(['e', 'E']);
        string tail = exponentAt < 0 ? string.Empty : body[exponentAt..];
        string number = exponentAt < 0 ? body : body[..exponentAt];
        int missing = MissingSignificantDigits(number, format, precision);
        number = number.Contains('.', StringComparison.Ordinal) ? number : number + ".";
        return number + new string('0', Math.Max(missing, 0)) + tail;
    }

    private static int MissingSignificantDigits(string number, char format, int precision)
    {
        int wanted = format is 'g' or 'G' ? (precision < 0 ? 6 : precision) : 0;
        int significant = number.Replace(".", string.Empty, StringComparison.Ordinal).TrimStart('0').Length;
        int loneZero = number == "0" ? 1 : 0;
        return wanted - significant - loneZero;
    }

    private static string GroupIntegerPart(string body)
    {
        int pointAt = body.IndexOf('.', StringComparison.Ordinal);
        return pointAt < 0 ? Group(body) : Group(body[..pointAt]) + body[pointAt..];
    }

    private static string Group(string digits)
    {
        int head = digits.Length % 3 == 0 ? 3 : digits.Length % 3;
        System.Text.StringBuilder text = new(digits[..head]);
        for (int index = head; index < digits.Length; index += 3)
        {
            text.Append(',').Append(digits, index, 3);
        }

        return text.ToString();
    }
}
