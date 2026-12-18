using System.Globalization;
using System.Text;
using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Stats.Values;

/// <summary>
/// A value's text as Miller's <c>String()</c> gives it for grouping keys and string-valued
/// statistics: a scalar's output text; a map or array as Miller's multi-line JSON, two spaces to a
/// level, with an array of scalars kept on one line.
/// </summary>
internal static class MillerValueText
{
    private static readonly Dictionary<char, string> Escapes = new()
    {
        ['"'] = "\\\"",
        ['\\'] = "\\\\",
        ['\n'] = "\\n",
        ['\r'] = "\\r",
        ['\t'] = "\\t",
        ['\b'] = "\\b",
        ['\f'] = "\\f",
    };

    /// <summary>Gets a value's text.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The text.</returns>
    public static string Of(MillerValue value)
    {
        if (!IsCollection(value))
        {
            return value.OutputText;
        }

        StringBuilder json = new();
        AppendJson(json, value, 0);
        return json.ToString();
    }

    /// <summary>Counts a text's characters as Miller's <c>UTF8Strlen</c>: code points, not UTF-16 units.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The number of code points.</returns>
    public static long CodePointLength(string text) => text.EnumerateRunes().Count();

    private static bool IsCollection(MillerValue value) => value.Kind is MillerValueKind.Map or MillerValueKind.Array;

    private static void AppendJson(StringBuilder json, MillerValue value, int depth)
    {
        switch (value.Kind)
        {
            case MillerValueKind.Map:
                AppendMap(json, value.MapValue, depth);
                break;
            case MillerValueKind.Array:
                AppendArray(json, value.ArrayValue, depth);
                break;
            case MillerValueKind.String or MillerValueKind.Empty:
                AppendQuoted(json, value.OutputText);
                break;
            default:
                json.Append(value.OutputText);
                break;
        }
    }

    private static void AppendMap(StringBuilder json, MillerMap map, int depth)
    {
        if (map.Count == 0)
        {
            json.Append("{}");
            return;
        }

        json.Append("{\n");
        string separator = string.Empty;
        foreach (KeyValuePair<string, MillerValue> field in map)
        {
            json.Append(separator).Append(' ', 2 * (depth + 1));
            AppendQuoted(json, field.Key);
            json.Append(": ");
            AppendJson(json, field.Value, depth + 1);
            separator = ",\n";
        }

        json.Append('\n').Append(' ', 2 * depth).Append('}');
    }

    private static void AppendArray(StringBuilder json, IReadOnlyList<MillerValue> elements, int depth)
    {
        bool multiLine = elements.Any(IsCollection);
        string separator = multiLine ? ",\n" + new string(' ', 2 * (depth + 1)) : ", ";
        json.Append('[').Append(multiLine ? separator[1..] : string.Empty);
        for (int index = 0; index < elements.Count; index++)
        {
            json.Append(index > 0 ? separator : string.Empty);
            AppendJson(json, elements[index], depth + 1);
        }

        json.Append(multiLine ? "\n" + new string(' ', 2 * depth) : string.Empty).Append(']');
    }

    private static void AppendQuoted(StringBuilder json, string text)
    {
        json.Append('"');
        foreach (char character in text)
        {
            if (Escapes.TryGetValue(character, out string? escape))
            {
                json.Append(escape);
            }
            else if (character < ' ')
            {
                json.Append("\\u").Append(((int)character).ToString("x4", CultureInfo.InvariantCulture));
            }
            else
            {
                json.Append(character);
            }
        }

        json.Append('"');
    }
}
