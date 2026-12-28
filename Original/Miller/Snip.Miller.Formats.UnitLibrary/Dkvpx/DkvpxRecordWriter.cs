using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Json;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Dkvpx;

/// <summary>
/// Writes DKVPX as mlr 6.24.0 does: each field as name, pair separator and value, joined by the field separator, then the
/// record separator. A name or value holding the field separator, the pair separator, a double quote, a carriage return or
/// a line feed is written in double quotes; an empty record is the record separator alone.
/// </summary>
public sealed class DkvpxRecordWriter : IRecordWriter
{
    private readonly WriterSeparators separators;
    private readonly FieldTextStyle fieldText;

    /// <summary>Initializes a new instance of the <see cref="DkvpxRecordWriter"/> class.</summary>
    /// <param name="options">The writer options.</param>
    public DkvpxRecordWriter(RecordWriterOptions options)
    {
        this.separators = WriterSeparators.Resolve(options, DkvpxFormat.Separators);
        this.fieldText = options.FieldText;
    }

    /// <inheritdoc/>
    public void WriteRecord(MillerMap record, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(output);
        string separator = string.Empty;
        foreach (KeyValuePair<string, MillerValue> field in record)
        {
            output.Write(separator);
            output.Write(this.fieldText.Name(this.Quoted(field.Key)));
            output.Write(this.separators.Pair);
            output.Write(this.fieldText.Value(this.Quoted(FieldValueText.Of(field.Value))));
            separator = this.separators.Field;
        }

        output.Write(this.separators.Record);
    }

    /// <inheritdoc/>
    public void EndOfStream(TextWriter output)
    {
    }

    /// <summary>Gives a name or value in double quotes when it needs them, which is decided once its control characters are text.</summary>
    private string Quoted(string text)
    {
        string shown = this.fieldText.WithoutControls(text);
        return this.NeedsQuotes(shown) ? "\"" + shown.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"" : shown;
    }

    private bool NeedsQuotes(string text) =>
        text.AsSpan().ContainsAny('\n', '\r', '"')
        || text.Contains(this.separators.Field, StringComparison.Ordinal)
        || text.Contains(this.separators.Pair, StringComparison.Ordinal);
}
