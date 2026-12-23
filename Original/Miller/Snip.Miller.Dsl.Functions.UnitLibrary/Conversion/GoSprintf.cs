using System.Globalization;
using System.Text;

namespace Snip.Miller.Dsl.Functions.ConversionFunctions;

/// <summary>
/// Go's <c>fmt.Sprintf</c> for a format with one <c>%</c> directive and one argument (an int, a float
/// or a number's text), as Miller's <c>fmtnum</c> formatters call it, including Go's
/// <c>%!verb(type=value)</c>, <c>%!(NOVERB)</c> and <c>%!(EXTRA ...)</c> texts for a directive that does
/// not fit the argument. A number's text never needs escaping, so <c>%q</c> only adds quotes.
/// </summary>
internal static class GoSprintf
{
    private const string IntegerVerbs = "dxXoOb";
    private const string FloatVerbs = "eEfFgG";

    /// <summary>Formats an int.</summary>
    /// <param name="format">A format with exactly one <c>%</c>.</param>
    /// <param name="value">The int.</param>
    /// <param name="grouped">Whether <c>%d</c> groups digits in threes (Miller's <c>%_d</c>).</param>
    /// <param name="typeName">The Go type an error text names: <c>int64</c>, or <c>int</c> for a float Miller has made an int.</param>
    /// <returns>The text.</returns>
    public static string FormatInteger(string format, long value, bool grouped, string typeName = "int64") =>
        Format(format, typeName + "=" + value.ToString(CultureInfo.InvariantCulture), (verb, directive) => IsOneOf(verb, IntegerVerbs)
            ? GoNumberDirectives.FormatInteger(value, verb[0], directive, grouped)
            : Bad(verb, typeName, GoNumberDirectives.FormatInteger(value, 'd', directive, grouped: false)));

    /// <summary>Formats a float.</summary>
    /// <param name="format">A format with exactly one <c>%</c>.</param>
    /// <param name="value">The float.</param>
    /// <param name="grouped">Whether <c>%f</c> groups the integer digits in threes (Miller's <c>%_f</c>).</param>
    /// <returns>The text.</returns>
    public static string FormatFloat(string format, double value, bool grouped) =>
        Format(format, "float64=" + GoNumberDirectives.FormatFloat(value, 'g', new GoFormatDirective(), grouped: false), (verb, directive) => IsOneOf(verb, FloatVerbs)
            ? GoNumberDirectives.FormatFloat(value, verb[0], directive, grouped)
            : Bad(verb, "float64", GoNumberDirectives.FormatFloat(value, 'g', directive, grouped: false)));

    /// <summary>Formats a number's text with <c>%s</c>, <c>%v</c> or <c>%q</c>.</summary>
    /// <param name="format">A format with exactly one <c>%</c>.</param>
    /// <param name="value">The number's text: ASCII that never needs escaping.</param>
    /// <returns>The text.</returns>
    public static string FormatString(string format, string value) =>
        Format(format, "string=" + value, (verb, directive) => FormatStringDirective(verb, directive, Truncate(value, directive)));

    private static string FormatStringDirective(string verb, GoFormatDirective directive, string value) => verb switch
    {
        "s" => directive.Pad(value),
        "v" => directive.Pad(directive.Sharp ? "\"" + value + "\"" : value),
        "q" => directive.Pad(directive.Sharp ? "`" + value + "`" : "\"" + value + "\""),
        _ => Bad(verb, "string", directive.Pad(value)),
    };

    private static bool IsOneOf(string verb, string verbs) => verb.Length == 1 && verbs.Contains(verb[0], StringComparison.Ordinal);

    private static string Format(string format, string extra, Func<string, GoFormatDirective, string> formatArgument)
    {
        int percentAt = format.IndexOf('%', StringComparison.Ordinal);
        GoFormatDirective directive = GoFormatDirective.Parse(format, percentAt + 1, out int verbIndex);
        StringBuilder text = new(format[..percentAt]);
        if (verbIndex == format.Length)
        {
            return text.Append("%!(NOVERB)%!(EXTRA ").Append(extra).Append(')').ToString();
        }

        int verbLength = char.IsSurrogatePair(format, verbIndex) ? 2 : 1;
        string verb = format.Substring(verbIndex, verbLength);
        return text.Append(formatArgument(verb, directive)).Append(format, verbIndex + verbLength, format.Length - verbIndex - verbLength).ToString();
    }

    private static string Bad(string verb, string typeName, string value) => $"%!{verb}({typeName}={value})";

    private static string Truncate(string value, GoFormatDirective directive) =>
        directive.Precision is int precision && precision < value.Length ? value[..precision] : value;
}
