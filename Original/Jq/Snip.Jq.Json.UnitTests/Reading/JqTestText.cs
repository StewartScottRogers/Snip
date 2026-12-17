using System.Globalization;
using System.Text;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Json.Reading;

/// <summary>Renders read values compactly, as <c>jq -c</c> would for the cases the tests use, and reads whole inputs.</summary>
internal static class JqTestText
{
    public static string Render(JqValue value)
    {
        return value switch
        {
            JqNull => "null",
            JqBoolean boolean => boolean.Value ? "true" : "false",
            JqNumber number => number.Literal ?? number.Value.ToString("R", CultureInfo.InvariantCulture),
            JqString text => "\"" + text.Value + "\"",
            JqArray array => "[" + string.Join(",", array.Elements.Select(Render)) + "]",
            _ => RenderObject((JqObject)value),
        };
    }

    /// <summary>Reads every input value from <paramref name="input"/> (each character one byte, Latin-1), rendered and joined with <c>|</c>; errors as <c>error: message</c>.</summary>
    public static string ReadAll(string input, JqInputOptions options)
    {
        return ReadAll([input], options);
    }

    public static string ReadAll(string[] inputs, JqInputOptions options)
    {
        JqInputReader reader = new(inputs.Select(input => new ReadOnlyMemory<byte>(Encoding.Latin1.GetBytes(input))), options);
        List<string> results = [];
        for (JqReadResult result = reader.Next(); result.Outcome != JqReadOutcome.End; result = reader.Next())
        {
            results.Add(result.Outcome == JqReadOutcome.Error ? "error: " + result.ErrorMessage : Render(result.Value!));
            if (results.Count > 100)
            {
                Assert.Fail("The reader did not end.");
            }
        }

        return string.Join("|", results);
    }

    public static string ReadAll(string input, JqParserOptions parserOptions)
    {
        return ReadAll(input, new JqInputOptions(false, false, parserOptions));
    }

    private static string RenderObject(JqObject value)
    {
        IEnumerable<string> members = value.Keys.Select(key =>
        {
            value.TryGetValue(key, out JqValue? member);
            return "\"" + key + "\":" + Render(member!);
        });
        return "{" + string.Join(",", members) + "}";
    }
}
