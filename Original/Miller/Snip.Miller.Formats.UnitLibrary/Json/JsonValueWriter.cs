using Snip.Miller.Records;

namespace Snip.Miller.Formats.Json;

/// <summary>
/// Writes a record's map as mlr 6.24.0's JSON writer does, on one line or stacked: stacked, each field takes a line
/// indented two spaces per level, and an array stays on one line unless it holds a map or an array.
/// </summary>
internal sealed class JsonValueWriter
{
    private const string ShortEscaped = "\"\\\b\f\n\r\t";

    private static readonly string[] ShortEscapes = ["\\\"", "\\\\", "\\b", "\\f", "\\n", "\\r", "\\t"];

    private readonly bool quoteAll;

    /// <summary>Initializes a new instance of the <see cref="JsonValueWriter"/> class.</summary>
    /// <param name="quoteAll">Whether every scalar is written as a quoted string (<c>--jvquoteall</c>).</param>
    public JsonValueWriter(bool quoteAll) => this.quoteAll = quoteAll;

    /// <summary>Writes a record as one JSON object, without a line feed after it.</summary>
    /// <param name="record">The record.</param>
    /// <param name="stacked">Whether the object spans lines.</param>
    /// <param name="output">Where the text goes.</param>
    public void WriteRecord(MillerMap record, bool stacked, TextWriter output) => this.WriteMap(record, stacked, 0, output);

    /// <summary>Writes a string as a quoted JSON string: <c>"</c> and <c>\</c> escaped, a control character as <c>\b</c>, <c>\f</c>, <c>\n</c>, <c>\r</c>, <c>\t</c> or <c>\u00XX</c>, anything else as it is.</summary>
    /// <param name="text">The string.</param>
    /// <param name="output">Where the text goes.</param>
    internal static void WriteString(string text, TextWriter output)
    {
        output.Write('"');
        foreach (char character in text)
        {
            output.Write(Escape(character));
        }

        output.Write('"');
    }

    private static string Escape(char character)
    {
        int shortEscape = ShortEscaped.IndexOf(character);
        return shortEscape >= 0 ? ShortEscapes[shortEscape]
            : character < ' ' ? $"\\u{(int)character:x4}"
            : character.ToString();
    }

    /// <summary>Gets whether a value is a map or an array.</summary>
    /// <param name="value">The value.</param>
    /// <returns><see langword="true"/> for a map or an array.</returns>
    internal static bool IsCollection(MillerValue value) => value.Kind is MillerValueKind.Map or MillerValueKind.Array;

    private static string FormattedNumber(MillerValue value) => value.Kind == MillerValueKind.Int
        ? MillerNumberFormatter.FormatInt(value.IntValue)
        : MillerNumberFormatter.FormatFloat(value.FloatValue);

    private static void WriteItems<T>(IEnumerable<T> items, string brackets, bool stacked, int depth, TextWriter output, Action<T> writeItem)
    {
        string lineStart = stacked ? "\n" + new string(' ', 2 * (depth + 1)) : string.Empty;
        output.Write(brackets[0]);
        string separator = lineStart;
        foreach (T item in items)
        {
            output.Write(separator);
            writeItem(item);
            separator = stacked ? "," + lineStart : ", ";
        }

        output.Write(stacked ? "\n" + new string(' ', 2 * depth) : string.Empty);
        output.Write(brackets[1]);
    }

    /// <summary>Writes any value as JSON, without a line feed after it.</summary>
    /// <param name="value">The value.</param>
    /// <param name="stacked">Whether a map, or an array that holds a map or an array, spans lines.</param>
    /// <param name="depth">How many maps and arrays hold the value, which sets the indentation.</param>
    /// <param name="output">Where the text goes.</param>
    internal void WriteValue(MillerValue value, bool stacked, int depth, TextWriter output)
    {
        switch (value.Kind)
        {
            case MillerValueKind.Map:
                this.WriteMap(value.MapValue, stacked, depth, output);
                break;
            case MillerValueKind.Array:
                WriteItems(value.ArrayValue, "[]", stacked && value.ArrayValue.Any(IsCollection), depth, output, element => this.WriteValue(element, stacked, depth + 1, output));
                break;
            default:
                this.WriteScalar(value, output);
                break;
        }
    }

    private void WriteMap(MillerMap map, bool stacked, int depth, TextWriter output) =>
        WriteItems(map, "{}", stacked && map.Count > 0, depth, output, field =>
        {
            WriteString(field.Key, output);
            output.Write(": ");
            this.WriteValue(field.Value, stacked, depth + 1, output);
        });

    private void WriteScalar(MillerValue value, TextWriter output)
    {
        if (this.quoteAll || IsString(value))
        {
            WriteString(value.OutputText, output);
            return;
        }

        output.Write(IsNumberNotWrittenAsJson(value) ? FormattedNumber(value) : value.OutputText);
    }

    private static bool IsString(MillerValue value) => value.Kind is MillerValueKind.String or MillerValueKind.Empty;

    // An int written -0 is a JSON number, but Miller writes the int's value; a float written -0 keeps its sign.
    private static bool IsNumberNotWrittenAsJson(MillerValue value) =>
        value.IsNumeric && (!JsonValueParser.IsNumber(value.OutputText) || (value.Kind == MillerValueKind.Int && value.OutputText == "-0"));
}
