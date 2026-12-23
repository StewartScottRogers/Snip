using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Json;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Dkvp;

/// <summary>Writes DKVP: each field as name, pair separator and value, joined by the field separator, then the record separator; an empty record is the record separator alone.</summary>
public sealed class DkvpRecordWriter : IRecordWriter
{
    private readonly WriterSeparators separators;
    private readonly FieldTextStyle fieldText;

    /// <summary>Initializes a new instance of the <see cref="DkvpRecordWriter"/> class.</summary>
    /// <param name="options">The writer options.</param>
    public DkvpRecordWriter(RecordWriterOptions options)
    {
        this.separators = WriterSeparators.Resolve(options, DkvpFormat.Separators);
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
            output.Write(this.fieldText.Name(field.Key));
            output.Write(this.separators.Pair);
            output.Write(this.fieldText.Value(FieldValueText.Of(field.Value)));
            separator = this.separators.Field;
        }

        output.Write(this.separators.Record);
    }

    /// <inheritdoc/>
    public void EndOfStream(TextWriter output)
    {
    }
}
