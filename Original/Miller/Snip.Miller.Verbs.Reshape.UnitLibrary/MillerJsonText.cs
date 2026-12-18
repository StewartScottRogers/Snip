using System.Globalization;
using System.Text;
using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

/// <summary>
/// Miller's multi-line JSON for a map or an array value, as Go's <c>Mlrval.String()</c> gives it
/// (measured on mlr 6.24.0): two-space indent, an array of scalars on one line, strings escaped as
/// Miller's <c>millerJSONEncodeString</c> does.
/// </summary>
internal static class MillerJsonText
{
    private static readonly Dictionary<char, string> Escapes = new()
    {
        ['\\'] = "\\\\",
        ['\b'] = "\\b",
        ['\f'] = "\\f",
        ['\n'] = "\\n",
        ['\r'] = "\\r",
        ['\t'] = "\\t",
        ['"'] = "\\\"",
    };

    /// <summary>Encodes a value.</summary>
    /// <param name="value">The value.</param>
    /// <returns>Its JSON text.</returns>
    public static string Encode(MillerValue value)
    {
        StringBuilder text = new();
        Write(text, value, 0);
        return text.ToString();
    }

    private static void Write(StringBuilder text, MillerValue value, int indent)
    {
        if (value.Kind == MillerValueKind.Map)
        {
            WriteMap(text, value.MapValue, indent);
        }
        else if (value.Kind == MillerValueKind.Array)
        {
            WriteArray(text, value.ArrayValue, indent);
        }
        else if (value.Kind is MillerValueKind.String or MillerValueKind.Empty)
        {
            WriteString(text, value.OutputText);
        }
        else
        {
            text.Append(value.OutputText);
        }
    }

    private static void WriteMap(StringBuilder text, MillerMap map, int indent)
    {
        if (map.Count == 0)
        {
            text.Append("{}");
            return;
        }

        text.Append("{\n");
        int written = 0;
        foreach (KeyValuePair<string, MillerValue> field in map)
        {
            text.Append(written++ == 0 ? string.Empty : ",\n").Append(' ', indent + 2);
            WriteString(text, field.Key);
            text.Append(": ");
            Write(text, field.Value, indent + 2);
        }

        text.Append('\n').Append(' ', indent).Append('}');
    }

    private static void WriteArray(StringBuilder text, IReadOnlyList<MillerValue> elements, int indent)
    {
        if (elements.Count == 0)
        {
            text.Append("[]");
        }
        else if (elements.Any(element => element.Kind is MillerValueKind.Map or MillerValueKind.Array))
        {
            WriteMultiLineArray(text, elements, indent);
        }
        else
        {
            text.Append('[').AppendJoin(", ", elements.Select(element => Encode(element))).Append(']');
        }
    }

    private static void WriteMultiLineArray(StringBuilder text, IReadOnlyList<MillerValue> elements, int indent)
    {
        text.Append("[\n");
        for (int index = 0; index < elements.Count; index++)
        {
            text.Append(index == 0 ? string.Empty : ",\n").Append(' ', indent + 2);
            Write(text, elements[index], indent + 2);
        }

        text.Append('\n').Append(' ', indent).Append(']');
    }

    private static void WriteString(StringBuilder text, string value)
    {
        text.Append('"');
        foreach (char character in value)
        {
            text.Append(Escape(character));
        }

        text.Append('"');
    }

    private static string Escape(char character)
    {
        if (Escapes.TryGetValue(character, out string? escaped))
        {
            return escaped;
        }

        return character < ' ' ? "\\u" + ((int)character).ToString("x4", CultureInfo.InvariantCulture) : character.ToString();
    }
}
