using System.Globalization;
using System.Text;

namespace Snip.Miller.Dsl.Functions.StatsFunctions;

/// <summary>
/// Gives a value's text as Go's <c>Mlrval.OriginalString</c> does: a scalar's own text, and an
/// array or a map as Miller's JSON (an array of scalars on one line, anything else one element per
/// line, indented by two spaces a level). The stats functions count, group and measure values by it.
/// </summary>
internal static class MillerElementText
{
    private static readonly Dictionary<char, string> NamedEscapes = new()
    {
        ['"'] = "\\\"",
        ['\\'] = "\\\\",
        ['\n'] = "\\n",
        ['\r'] = "\\r",
        ['\t'] = "\\t",
    };

    /// <summary>Gives the text of <paramref name="value"/>.</summary>
    /// <param name="value">The value.</param>
    /// <returns>A scalar's output text, or a collection's JSON text.</returns>
    public static string Of(MillerValue value) => value.Kind switch
    {
        MillerValueKind.Map or MillerValueKind.Array => Nested(value, 0),
        _ => value.OutputText,
    };

    private static string Nested(MillerValue value, int depth) => value.Kind switch
    {
        MillerValueKind.Map => MapText(value.MapValue, depth),
        MillerValueKind.Array => ArrayText(value.ArrayValue, depth),
        MillerValueKind.String or MillerValueKind.Empty => Quote(value.OutputText),
        _ => value.OutputText,
    };

    private static string MapText(MillerMap map, int depth) =>
        map.Count == 0
            ? "{}"
            : Lines('{', map.Select(field => Quote(field.Key) + ": " + Nested(field.Value, depth + 1)), '}', depth);

    private static string ArrayText(IReadOnlyList<MillerValue> elements, int depth)
    {
        if (elements.All(element => element.Kind is not (MillerValueKind.Map or MillerValueKind.Array)))
        {
            return "[" + string.Join(", ", elements.Select(element => Nested(element, depth))) + "]";
        }

        return Lines('[', elements.Select(element => Nested(element, depth + 1)), ']', depth);
    }

    private static string Lines(char open, IEnumerable<string> entries, char close, int depth)
    {
        string indent = new(' ', 2 * (depth + 1));
        return open + "\n" + string.Join(",\n", entries.Select(entry => indent + entry)) + "\n" + new string(' ', 2 * depth) + close;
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
        if (NamedEscapes.TryGetValue(character, out string? named))
        {
            return named;
        }

        return character < ' ' ? "\\u" + ((int)character).ToString("x4", CultureInfo.InvariantCulture) : character.ToString();
    }
}
