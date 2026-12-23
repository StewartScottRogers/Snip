using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Json;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Nidx;

/// <summary>Writes NIDX: each field's value, joined by the field separator, then the record separator; field names are dropped.</summary>
public sealed class NidxRecordWriter : IRecordWriter
{
    private readonly WriterSeparators separators;

    /// <summary>Initializes a new instance of the <see cref="NidxRecordWriter"/> class.</summary>
    /// <param name="options">The writer options.</param>
    public NidxRecordWriter(RecordWriterOptions options) => this.separators = WriterSeparators.Resolve(options, NidxFormat.Separators);

    /// <inheritdoc/>
    public void WriteRecord(MillerMap record, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(output);
        string separator = string.Empty;
        foreach (KeyValuePair<string, MillerValue> field in record)
        {
            output.Write(separator);
            output.Write(FieldValueText.Of(field.Value));
            separator = this.separators.Field;
        }

        output.Write(this.separators.Record);
    }

    /// <inheritdoc/>
    public void EndOfStream(TextWriter output)
    {
    }
}
