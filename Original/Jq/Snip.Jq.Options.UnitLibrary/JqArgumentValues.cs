using System.Text;
using Snip.Jq.Json.Reading;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Options;

/// <summary>
/// Turns argument text and argument files into values: <c>jv_parse</c> for <c>--argjson</c> and <c>--jsonargs</c>,
/// and <c>jv_load_file</c> (<c>src/jv_file.c</c>) for <c>--slurpfile</c> and <c>--rawfile</c>.
/// </summary>
internal static class JqArgumentValues
{
    /// <summary>
    /// Parses exactly one JSON value, as <c>jv_parse</c> does: no value, a parse error or a second value makes the
    /// text invalid.
    /// </summary>
    /// <returns>The value, or <see langword="null"/> when the text is not exactly one JSON value.</returns>
    public static JqValue? ParseSingleValue(string text)
    {
        JqJsonParser parser = new(JqParserOptions.None);
        parser.SetBuffer(Encoding.UTF8.GetBytes(text), isPartial: false);
        JqReadResult first = parser.Next();
        bool single = first.Outcome == JqReadOutcome.Value && parser.Next().Outcome == JqReadOutcome.End;
        return single ? first.Value : null;
    }

    /// <summary>Reads every JSON value of a <c>--slurpfile</c> file into an array.</summary>
    /// <returns>The array, or the parse error's message in <paramref name="error"/>.</returns>
    public static JqArray? SlurpValues(byte[] bytes, out string? error)
    {
        JqJsonParser parser = new(JqParserOptions.None);
        parser.SetBuffer(bytes, isPartial: false);
        List<JqValue> values = [];
        error = null;
        for (JqReadResult result = parser.Next(); result.Outcome != JqReadOutcome.End; result = parser.Next())
        {
            if (result.Outcome == JqReadOutcome.Error)
            {
                error = result.ErrorMessage;
                return null;
            }

            values.Add(result.Value!);
        }

        return new JqArray(values);
    }

    /// <summary>A <c>--rawfile</c> file as one string, each invalid UTF-8 sequence one U+FFFD.</summary>
    public static JqString RawText(byte[] bytes)
    {
        return new JqString(JqUtf8.Decode(bytes));
    }
}
