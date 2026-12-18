using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Miller.Dsl.Functions.ConversionFunctions;

/// <summary>
/// Writes a value as Miller's <c>Mlrval.String()</c> does: a scalar as it prints, absent as
/// <c>(absent)</c>, and a map or array as Miller's multi-line JSON (<c>pkg/mlrval/mlrval_json.go</c>),
/// with an array of scalars on one line.
/// </summary>
internal static class MillerValueText
{
    private const string Indent = "  ";

    /// <summary>Miller's <c>isValidJSONNumber</c>: <c>-?(0|[1-9][0-9]*)(\.[0-9]+)?([eE][+-]?[0-9]+)?</c>.</summary>
    private static readonly Regex JsonNumber = new(@"\A-?(0|[1-9][0-9]*)(\.[0-9]+)?([eE][+-]?[0-9]+)?\z", RegexOptions.CultureInvariant);

    /// <summary>The escapes of Miller's <c>millerJSONEncodeString</c>; other control characters become <c>\u00XX</c>.</summary>
    private static readonly Dictionary<char, string> JsonEscapes = new()
    {
        ['\\'] = "\\\\",
        ['"'] = "\\\"",
        ['\b'] = "\\b",
        ['\f'] = "\\f",
        ['\n'] = "\\n",
        ['\r'] = "\\r",
        ['\t'] = "\\t",
    };

    /// <summary>Writes <paramref name="value"/> as Miller's <c>String()</c> does.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The text.</returns>
    public static string Format(MillerValue value) => value.Kind switch
    {
        MillerValueKind.Absent => "(absent)",
        MillerValueKind.Map or MillerValueKind.Array => WriteJson(new StringBuilder(), value, 1).ToString(),
        _ => value.OutputText,
    };

    private static StringBuilder WriteJson(StringBuilder text, MillerValue value, int depth) => value.Kind switch
    {
        MillerValueKind.Map => WriteMap(text, value.MapValue, depth),
        MillerValueKind.Array => WriteArray(text, value.ArrayValue, depth),
        MillerValueKind.String or MillerValueKind.Empty or MillerValueKind.Bytes => WriteQuoted(text, value.OutputText),
        _ => text.Append(ScalarJson(value)),
    };

    /// <summary>An int in decimal, a float as read when that is valid JSON and re-rendered when not, anything else as it prints.</summary>
    private static string ScalarJson(MillerValue value) => value.Kind switch
    {
        MillerValueKind.Int => value.IntValue.ToString(CultureInfo.InvariantCulture),
        MillerValueKind.Float => JsonNumber.IsMatch(value.OutputText) ? value.OutputText : MillerNumberFormatter.FormatFloat(value.FloatValue),
        _ => Format(value),
    };

    private static StringBuilder WriteMap(StringBuilder text, MillerMap map, int depth)
    {
        text.Append('{');
        int index = 0;
        foreach (KeyValuePair<string, MillerValue> entry in map)
        {
            StartLine(text, index, depth);
            WriteQuoted(text, entry.Key).Append(": ");
            WriteJson(text, entry.Value, depth + 1);
            index++;
        }

        return CloseMultiline(text, index, depth).Append('}');
    }

    private static StringBuilder WriteArray(StringBuilder text, IReadOnlyList<MillerValue> elements, int depth)
    {
        bool singleLine = elements.All(element => element.Kind is not (MillerValueKind.Map or MillerValueKind.Array));
        return singleLine ? WriteSingleLineArray(text, elements, depth) : WriteMultilineArray(text, elements, depth);
    }

    private static StringBuilder WriteSingleLineArray(StringBuilder text, IReadOnlyList<MillerValue> elements, int depth)
    {
        text.Append('[');
        for (int index = 0; index < elements.Count; index++)
        {
            text.Append(index == 0 ? string.Empty : ", ");
            WriteJson(text, elements[index], depth + 1);
        }

        return text.Append(']');
    }

    private static StringBuilder WriteMultilineArray(StringBuilder text, IReadOnlyList<MillerValue> elements, int depth)
    {
        text.Append('[');
        for (int index = 0; index < elements.Count; index++)
        {
            StartLine(text, index, depth);
            WriteJson(text, elements[index], depth + 1);
        }

        return CloseMultiline(text, elements.Count, depth).Append(']');
    }

    private static void StartLine(StringBuilder text, int index, int depth) =>
        text.Append(index == 0 ? "\n" : ",\n").Insert(text.Length, Indent, depth);

    private static StringBuilder CloseMultiline(StringBuilder text, int count, int depth) =>
        count == 0 ? text : text.Append('\n').Insert(text.Length, Indent, depth - 1);

    private static StringBuilder WriteQuoted(StringBuilder text, string value)
    {
        text.Append('"');
        foreach (char character in value)
        {
            text.Append(JsonEscapes.TryGetValue(character, out string? escape) ? escape : ControlEscapeOrSelf(character));
        }

        return text.Append('"');
    }

    private static string ControlEscapeOrSelf(char character) =>
        character < ' ' ? string.Create(CultureInfo.InvariantCulture, $"\\u{(int)character:x4}") : character.ToString();
}
