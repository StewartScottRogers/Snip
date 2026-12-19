using System.Text;
using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Join;

/// <summary>
/// A join-field value's text as mlr 6.24.0's <c>String()</c> gives it, which join groups and
/// compares by: a scalar's own output text, and a map or an array as Miller's multi-line JSON
/// (measured: <c>string({"a":1,"b":[1,2]})</c> gives <c>{</c>, <c>  "a": 1,</c>, <c>  "b": [1, 2]</c>, <c>}</c>).
/// </summary>
internal static class JoinValueText
{
    private static readonly Dictionary<char, string> ShortEscapes = new()
    {
        ['"'] = "\\\"",
        ['\\'] = "\\\\",
        ['\n'] = "\\n",
        ['\t'] = "\\t",
        ['\r'] = "\\r",
    };

    /// <summary>Gives the value's text.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The text join groups and compares by.</returns>
    internal static string Of(MillerValue value) => value.Kind switch
    {
        MillerValueKind.Map => MapText(value.MapValue, 0),
        MillerValueKind.Array => ArrayText(value.ArrayValue, 0),
        _ => value.OutputText,
    };

    private static string NestedText(MillerValue value, int depth) => value.Kind switch
    {
        MillerValueKind.Map => MapText(value.MapValue, depth),
        MillerValueKind.Array => ArrayText(value.ArrayValue, depth),
        MillerValueKind.Int or MillerValueKind.Float or MillerValueKind.Boolean or MillerValueKind.Null => value.OutputText,
        _ => Quote(value.OutputText),
    };

    private static string MapText(MillerMap map, int depth)
    {
        if (map.Count == 0)
        {
            return "{}";
        }

        string indent = new(' ', 2 * (depth + 1));
        IEnumerable<string> lines = map.Select(field => indent + Quote(field.Key) + ": " + NestedText(field.Value, depth + 1));
        return "{\n" + string.Join(",\n", lines) + "\n" + new string(' ', 2 * depth) + "}";
    }

    private static string ArrayText(IReadOnlyList<MillerValue> elements, int depth)
    {
        if (elements.Count == 0)
        {
            return "[]";
        }

        if (elements.All(element => element.Kind is not (MillerValueKind.Map or MillerValueKind.Array)))
        {
            return "[" + string.Join(", ", elements.Select(element => NestedText(element, depth))) + "]";
        }

        string indent = new(' ', 2 * (depth + 1));
        IEnumerable<string> lines = elements.Select(element => indent + NestedText(element, depth + 1));
        return "[\n" + string.Join(",\n", lines) + "\n" + new string(' ', 2 * depth) + "]";
    }

    private static string Quote(string text)
    {
        StringBuilder quoted = new("\"");
        foreach (char character in text)
        {
            quoted.Append(Escape(character));
        }

        return quoted.Append('"').ToString();
    }

    private static string Escape(char character)
    {
        if (ShortEscapes.TryGetValue(character, out string? escape))
        {
            return escape;
        }

        return character < ' ' ? $"\\u{(int)character:x4}" : character.ToString();
    }
}
