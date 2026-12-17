using System.Text;
using Snip.Jq.Json.Reading;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Json.Writing;

/// <summary>Reads one JSON value from text, so the writing tests can start from the inputs they gave jq.</summary>
internal static class JqWritingTestValues
{
    public static JqValue Parse(string json)
    {
        JqJsonParser parser = new(JqParserOptions.None);
        parser.SetBuffer(Encoding.UTF8.GetBytes(json), isPartial: false);
        JqReadResult result = parser.Next();
        Assert.AreEqual(JqReadOutcome.Value, result.Outcome, result.ErrorMessage);
        return result.Value!;
    }

    public static JqValue Nested(int depth, JqValue innermost)
    {
        JqValue value = innermost;
        for (int level = 0; level < depth; level++)
        {
            value = new JqArray([value]);
        }

        return value;
    }
}
