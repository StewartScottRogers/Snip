using System.Globalization;
using System.Text;
using Snip.Miller.Formats.Abstractions;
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
    private readonly FieldTextStyle fieldText;

    /// <summary>Initializes a new instance of the <see cref="JsonValueWriter"/> class.</summary>
    /// <param name="quoteAll">Whether every scalar is written as a quoted string (<c>--jvquoteall</c>).</param>
    /// <param name="fieldText">What each key and scalar, quoted and escaped, is passed through just before it is written.</param>
    public JsonValueWriter(bool quoteAll, FieldTextStyle fieldText)
    {
        this.quoteAll = quoteAll;
        this.fieldText = fieldText;
    }

    /// <summary>Writes a record as one JSON object, without a line feed after it.</summary>
    /// <param name="record">The record.</param>
    /// <param name="stacked">Whether the object spans lines.</param>
    /// <param name="output">Where the text goes.</param>
    public void WriteRecord(MillerMap record, bool stacked, TextWriter output) => this.WriteValue(MillerValue.FromMap(record), stacked, output);

    /// <summary>
    /// Stops the output at a record that holds an absent, before any of it is written. mlr 6.24.0 has a text for one with
    /// <c>--jvquoteall</c> only.
    /// </summary>
    /// <param name="record">The record about to be written.</param>
    /// <exception cref="MillerFormatException">The record holds an absent, however deep.</exception>
    public void ThrowIfNotWritable(MillerMap record)
    {
        if (!this.quoteAll && MillerAbsentValues.IsIn(MillerValue.FromMap(record)))
        {
            throw new MillerFormatException(MillerAbsentTextException.StandardErrorLine + "\nmlr: exiting due to data error");
        }
    }

    /// <summary>Gives a string as a quoted JSON string: <c>"</c> and <c>\</c> escaped, a control character as <c>\b</c>, <c>\f</c>, <c>\n</c>, <c>\r</c>, <c>\t</c> or <c>\u00XX</c>, anything else as it is.</summary>
    /// <param name="text">The string.</param>
    /// <returns>The JSON string.</returns>
    private static string Quoted(string text)
    {
        StringBuilder quoted = new(text.Length + 2);
        quoted.Append('"');
        foreach (char character in text)
        {
            int shortEscape = ShortEscaped.IndexOf(character);
            if (shortEscape >= 0)
            {
                quoted.Append(ShortEscapes[shortEscape]);
            }
            else if (character < ' ')
            {
                quoted.Append("\\u").Append(((int)character).ToString("x4", CultureInfo.InvariantCulture));
            }
            else
            {
                quoted.Append(character);
            }
        }

        return quoted.Append('"').ToString();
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
    /// <exception cref="MillerAbsentTextException">The value is or holds an absent, and not every scalar is quoted.</exception>
    internal void WriteValue(MillerValue value, bool stacked, TextWriter output)
    {
        Stack<JsonCollectionWriting> open = new();
        Action<string, TextWriter> writeName = this.WriteName;
        this.WriteScalarOrStart(value, stacked, open, output);
        while (open.TryPeek(out JsonCollectionWriting? innermost))
        {
            MillerValue? item = innermost.NextItem(writeName, output);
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

    private void WriteName(string name, TextWriter output) => output.Write(this.fieldText.Name(Quoted(name)));

    private void WriteScalar(MillerValue value, TextWriter output)
    {
        string text = value.Kind == MillerValueKind.Absent ? this.AbsentText() : value.OutputText;
        if (this.quoteAll || IsString(value))
        {
            text = Quoted(text);
        }
        else if (IsNumberNotWrittenAsJson(value, text))
        {
            text = FormattedNumber(value);
        }

        output.Write(this.fieldText.Value(text));
    }

    private string AbsentText() => this.quoteAll ? MillerAbsentValues.Text : throw new MillerAbsentTextException();

    private static bool IsString(MillerValue value) => value.Kind is MillerValueKind.String or MillerValueKind.Empty or MillerValueKind.Bytes;

    // An int written -0 is a JSON number, but Miller writes the int's value; a float written -0 keeps its sign.
    private static bool IsNumberNotWrittenAsJson(MillerValue value, string text) =>
        value.IsNumeric && (!JsonValueParser.IsNumber(text) || (value.Kind == MillerValueKind.Int && text == "-0"));
}
