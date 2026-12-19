using System.Text;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Strings.Formats;

/// <summary>
/// jq's <c>@csv</c> and <c>@tsv</c>: an array as one delimited line, null and NaN as nothing, booleans and numbers as
/// JSON, strings quoted and escaped as the format wants.
/// </summary>
internal static class JqDelimitedFormat
{
    private static readonly Dictionary<char, string> CsvEscapes = new() { ['"'] = "\"\"" };
    private static readonly Dictionary<char, string> TsvEscapes = new() { ['\t'] = "\\t", ['\r'] = "\\r", ['\n'] = "\\n", ['\\'] = "\\\\" };

    /// <summary>Formats an array as a CSV line.</summary>
    /// <param name="input">The array.</param>
    /// <returns>The line.</returns>
    public static JqValue Csv(JqValue input) => Format(input, "csv", "\"", ",", CsvEscapes);

    /// <summary>Formats an array as a TSV line.</summary>
    /// <param name="input">The array.</param>
    /// <returns>The line.</returns>
    public static JqValue Tsv(JqValue input) => Format(input, "tsv", string.Empty, "\t", TsvEscapes);

    private static JqString Format(JqValue input, string name, string quote, string separator, Dictionary<char, string> escapes)
    {
        if (input is not JqArray row)
        {
            throw JqTypeErrorText.For(input, $"cannot be {name}-formatted, only array");
        }

        StringBuilder line = new();
        for (int index = 0; index < row.Elements.Count; index++)
        {
            line.Append(index == 0 ? string.Empty : separator).Append(Field(row.Elements[index], quote, escapes));
        }

        return new JqString(line.ToString());
    }

    private static string Field(JqValue field, string quote, Dictionary<char, string> escapes) => field switch
    {
        JqNull => string.Empty,
        JqNumber number when double.IsNaN(number.Value) => string.Empty,
        JqBoolean or JqNumber => JqTypeErrorText.ToJson(field),
        JqString text => quote + JqStringEscaping.Escape(text.Value, escapes) + quote,
        _ => throw JqTypeErrorText.For(field, "is not valid in a csv row"),
    };
}
