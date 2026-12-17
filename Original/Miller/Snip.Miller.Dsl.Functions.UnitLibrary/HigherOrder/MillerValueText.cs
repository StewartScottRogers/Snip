using System.Globalization;
using System.Text;

namespace Snip.Miller.Dsl.Functions.HigherOrderFunctions;

/// <summary>
/// A value's text as Miller's <c>Mlrval.String()</c> gives it, which the higher-order functions sort by
/// and print in their messages: <c>(absent)</c> for absent, and a map or array as multi-line JSON with a
/// two-space indent, an array of scalars on one line.
/// </summary>
internal static class MillerValueText
{
    private static readonly Dictionary<char, string> NamedEscapes = new()
    {
        ['"'] = "\\\"",
        ['\\'] = "\\\\",
        ['\n'] = "\\n",
        ['\r'] = "\\r",
        ['\t'] = "\\t",
        ['\b'] = "\\b",
        ['\f'] = "\\f",
    };

    /// <summary>Returns the value's text.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The text.</returns>
    public static string Describe(MillerValue value) => value.Kind switch
    {
        MillerValueKind.Absent => "(absent)",
        MillerValueKind.Map or MillerValueKind.Array => WriteCollection(value),
        _ => value.OutputText,
    };

    private static string WriteCollection(MillerValue value)
    {
        StringBuilder text = new();
        Write(text, value, string.Empty);
        return text.ToString();
    }

    private static void Write(StringBuilder text, MillerValue value, string indent)
    {
        switch (value.Kind)
        {
            case MillerValueKind.Map:
                WriteMap(text, value.MapValue, indent);
                break;
            case MillerValueKind.Array:
                WriteArray(text, value.ArrayValue, indent);
                break;
            case MillerValueKind.String or MillerValueKind.Empty:
                WriteQuoted(text, value.OutputText);
                break;
            default:
                text.Append(Describe(value));
                break;
        }
    }

    private static void WriteMap(StringBuilder text, MillerMap map, string indent)
    {
        if (map.Count == 0)
        {
            text.Append("{}");
            return;
        }

        string inner = indent + "  ";
        text.Append("{\n");
        string separator = string.Empty;
        foreach (KeyValuePair<string, MillerValue> entry in map)
        {
            text.Append(separator).Append(inner);
            WriteQuoted(text, entry.Key);
            text.Append(": ");
            Write(text, entry.Value, inner);
            separator = ",\n";
        }

        text.Append('\n').Append(indent).Append('}');
    }

    private static void WriteArray(StringBuilder text, IReadOnlyList<MillerValue> elements, string indent)
    {
        if (elements.Any(IsCollection))
        {
            WriteArrayOnLines(text, elements, indent);
            return;
        }

        text.Append('[');
        for (int index = 0; index < elements.Count; index++)
        {
            text.Append(index == 0 ? string.Empty : ", ");
            Write(text, elements[index], indent);
        }

        text.Append(']');
    }

    private static bool IsCollection(MillerValue value) => value.Kind is MillerValueKind.Map or MillerValueKind.Array;

    private static void WriteArrayOnLines(StringBuilder text, IReadOnlyList<MillerValue> elements, string indent)
    {
        string inner = indent + "  ";
        text.Append("[\n");
        for (int index = 0; index < elements.Count; index++)
        {
            text.Append(index == 0 ? string.Empty : ",\n").Append(inner);
            Write(text, elements[index], inner);
        }

        text.Append('\n').Append(indent).Append(']');
    }

    private static void WriteQuoted(StringBuilder text, string value)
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
        if (NamedEscapes.TryGetValue(character, out string? escape))
        {
            return escape;
        }

        return character < ' '
            ? string.Create(CultureInfo.InvariantCulture, $"\\u{(int)character:x4}")
            : character.ToString();
    }
}
