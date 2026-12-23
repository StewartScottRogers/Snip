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
    public void WriteRecord(MillerMap record, bool stacked, TextWriter output) => this.WriteValue(MillerValue.FromMap(record), stacked, output);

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

    /// <summary>
    /// Writes any value as JSON, without a line feed after it, however deeply it nests: the collections being written
    /// are on the heap, not the call stack.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="stacked">Whether a map, or an array that holds a map or an array, spans lines.</param>
    /// <param name="output">Where the text goes.</param>
    internal void WriteValue(MillerValue value, bool stacked, TextWriter output)
    {
        Stack<JsonCollectionWriting> open = new();
        this.WriteScalarOrStart(value, stacked, open, output);
        while (open.TryPeek(out JsonCollectionWriting? innermost))
        {
            MillerValue? item = innermost.NextItem(output);
            if (item is null)
            {
                open.Pop().WriteEnd(output);
                continue;
            }

            this.WriteScalarOrStart(item, stacked, open, output);
        }
    }

    private void WriteScalarOrStart(MillerValue value, bool stacked, Stack<JsonCollectionWriting> open, TextWriter output)
    {
        if (!IsCollection(value))
        {
            this.WriteScalar(value, output);
            return;
        }

        JsonCollectionWriting collection = new(value, stacked, open.Count);
        collection.WriteStart(output);
        open.Push(collection);
    }

    private void WriteScalar(MillerValue value, TextWriter output)
    {
        if (this.quoteAll || IsString(value))
        {
            WriteString(value.OutputText, output);
            return;
        }

        output.Write(IsNumberNotWrittenAsJson(value) ? FormattedNumber(value) : value.OutputText);
    }

    private static bool IsString(MillerValue value) => value.Kind is MillerValueKind.String or MillerValueKind.Empty or MillerValueKind.Bytes;

    // An int written -0 is a JSON number, but Miller writes the int's value; a float written -0 keeps its sign.
    private static bool IsNumberNotWrittenAsJson(MillerValue value) =>
        value.IsNumeric && (!JsonValueParser.IsNumber(value.OutputText) || (value.Kind == MillerValueKind.Int && value.OutputText == "-0"));
}
