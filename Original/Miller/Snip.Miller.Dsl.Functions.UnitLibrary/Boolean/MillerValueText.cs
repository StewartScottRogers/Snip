using System.Globalization;
using System.Text;

namespace Snip.Miller.Dsl.Functions.BooleanFunctions;

/// <summary>
/// The text Miller's <c>Mlrval.String()</c> gives for a value, which <c>=~</c> matches against: a scalar's
/// output text, and a map or an array as multi-line JSON with two-space indentation, where an array that
/// holds no map or array stays on one line (<c>[1, 2]</c>).
/// </summary>
internal static class MillerValueText
{
    private const int IndentStep = 2;
    private const string NamedEscapeCharacters = "\"\\\n\t\r";

    private static readonly string[] NamedEscapes = ["\\\"", "\\\\", "\\n", "\\t", "\\r"];

    /// <summary>Gives the text of <paramref name="value"/>.</summary>
    /// <param name="value">The value.</param>
    /// <returns>Its text.</returns>
    public static string Of(MillerValue value)
    {
        if (value.Kind is not (MillerValueKind.Map or MillerValueKind.Array))
        {
            return value.OutputText;
        }

        StringBuilder text = new();
        AppendJson(text, value, 0);
        return text.ToString();
    }

    private static void AppendJson(StringBuilder text, MillerValue value, int indent)
    {
        if (value.Kind == MillerValueKind.Map)
        {
            AppendMap(text, value.MapValue, indent);
        }
        else if (value.Kind == MillerValueKind.Array)
        {
            AppendArray(text, value.ArrayValue, indent);
        }
        else if (value.Kind is MillerValueKind.String or MillerValueKind.Empty)
        {
            AppendQuoted(text, value.OutputText);
        }
        else
        {
            text.Append(value.OutputText);
        }
    }

    private static void AppendMap(StringBuilder text, MillerMap map, int indent)
    {
        if (map.Count == 0)
        {
            text.Append("{}");
            return;
        }

        text.Append("{\n");
        string separator = string.Empty;
        foreach (KeyValuePair<string, MillerValue> entry in map)
        {
            text.Append(separator).Append(' ', indent + IndentStep);
            AppendQuoted(text, entry.Key);
            text.Append(": ");
            AppendJson(text, entry.Value, indent + IndentStep);
            separator = ",\n";
        }

        text.Append('\n').Append(' ', indent).Append('}');
    }

    private static void AppendArray(StringBuilder text, IReadOnlyList<MillerValue> elements, int indent)
    {
        if (elements.Any(IsCollection))
        {
            AppendMultiLineArray(text, elements, indent);
            return;
        }

        text.Append('[');
        for (int index = 0; index < elements.Count; index++)
        {
            text.Append(index == 0 ? string.Empty : ", ");
            AppendJson(text, elements[index], indent);
        }

        text.Append(']');
    }

    private static bool IsCollection(MillerValue value) => value.Kind is MillerValueKind.Map or MillerValueKind.Array;

    private static void AppendMultiLineArray(StringBuilder text, IReadOnlyList<MillerValue> elements, int indent)
    {
        text.Append("[\n");
        for (int index = 0; index < elements.Count; index++)
        {
            text.Append(index == 0 ? string.Empty : ",\n").Append(' ', indent + IndentStep);
            AppendJson(text, elements[index], indent + IndentStep);
        }

        text.Append('\n').Append(' ', indent).Append(']');
    }

    private static void AppendQuoted(StringBuilder text, string value)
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
        int named = NamedEscapeCharacters.IndexOf(character, StringComparison.Ordinal);
        if (named >= 0)
        {
            return NamedEscapes[named];
        }

        return character < ' ' ? "\\u" + ((int)character).ToString("x4", CultureInfo.InvariantCulture) : character.ToString();
    }
}
