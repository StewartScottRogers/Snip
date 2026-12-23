using System.Globalization;
using System.Text;

namespace Snip.Miller.Dsl.Functions.CollectionsFunctions;

/// <summary>
/// Writes a Miller value as mlr 6.24.0's JSON text: single-line (<c>{"a": 1, "b": [1, 2]}</c>) or multi-line
/// with two-space indents, where an array of scalars stays on one line.
/// </summary>
internal static class MillerJsonEncoder
{
    private const string EscapedCharacters = "\\\"\b\f\n\r\t";

    private static readonly string[] Escapes = ["\\\\", "\\\"", "\\b", "\\f", "\\n", "\\r", "\\t"];

    /// <summary>Encodes <paramref name="value"/>.</summary>
    /// <param name="value">The value.</param>
    /// <param name="multiline">Whether to write maps, and arrays holding collections, over several lines.</param>
    /// <returns>The JSON text, or <see langword="null"/> when the value is or holds absent or a funct.</returns>
    public static string? Encode(MillerValue value, bool multiline) => EncodeValue(value, multiline, 1);

    /// <summary>Encodes a string as Miller does: quoted, with backslash, quote and control characters escaped.</summary>
    /// <param name="value">The string.</param>
    /// <returns>The quoted JSON string.</returns>
    public static string EncodeString(string value)
    {
        StringBuilder text = new("\"");
        foreach (char character in value)
        {
            text.Append(Escape(character));
        }

        return text.Append('"').ToString();
    }

    private static string? EncodeValue(MillerValue value, bool multiline, int depth) => value.Kind switch
    {
        MillerValueKind.Absent or MillerValueKind.Function => null,
        MillerValueKind.Map => EncodeMap(value.MapValue, multiline, depth),
        MillerValueKind.Array => EncodeArray(value.ArrayValue, multiline, depth),
        _ => EncodeScalar(value),
    };

    private static string? EncodeMap(MillerMap map, bool multiline, int depth)
    {
        List<string> parts = [];
        foreach (KeyValuePair<string, MillerValue> field in map)
        {
            string? encoded = EncodeValue(field.Value, multiline, depth + 1);
            if (encoded is null)
            {
                return null;
            }

            parts.Add(EncodeString(field.Key) + ": " + encoded);
        }

        return Join('{', '}', parts, multiline && parts.Count > 0, depth);
    }

    private static string? EncodeArray(IReadOnlyList<MillerValue> elements, bool multiline, int depth)
    {
        bool vertical = multiline && elements.Any(CollectionValues.IsCollection);
        List<string> parts = [];
        foreach (MillerValue element in elements)
        {
            string? encoded = EncodeValue(element, vertical, depth + 1);
            if (encoded is null)
            {
                return null;
            }

            parts.Add(encoded);
        }

        return Join('[', ']', parts, vertical, depth);
    }

    private static string Join(char open, char close, List<string> parts, bool vertical, int depth)
    {
        if (!vertical)
        {
            return open + string.Join(", ", parts) + close;
        }

        string indent = new(' ', 2 * depth);
        return open + "\n" + indent + string.Join(",\n" + indent, parts) + "\n" + new string(' ', 2 * (depth - 1)) + close;
    }

    private static string EncodeScalar(MillerValue value) => value.Kind switch
    {
        MillerValueKind.Empty => "\"\"",
        MillerValueKind.String or MillerValueKind.Bytes => EncodeString(value.OutputText),
        MillerValueKind.Int => MillerNumberFormatter.FormatInt(value.IntValue),
        MillerValueKind.Float => EncodeFloat(value),
        _ => value.OutputText,
    };

    private static string EncodeFloat(MillerValue value) =>
        MillerJsonDecoder.IsJsonNumber(value.OutputText) ? value.OutputText : MillerNumberFormatter.FormatFloat(value.FloatValue);

    private static string Escape(char character)
    {
        int index = EscapedCharacters.IndexOf(character, StringComparison.Ordinal);
        if (index >= 0)
        {
            return Escapes[index];
        }

        return character < ' ' ? "\\u" + ((int)character).ToString("x4", CultureInfo.InvariantCulture) : character.ToString();
    }
}
