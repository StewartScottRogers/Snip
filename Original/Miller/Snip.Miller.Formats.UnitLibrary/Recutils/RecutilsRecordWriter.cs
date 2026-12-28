using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Json;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Recutils;

/// <summary>
/// Writes GNU recutils as mlr 6.24.0 does: a <c>Name: value</c> line for each field and an empty line after each record, which is
/// all an empty record is. Each later line of a value starts with <c>+ </c>. Names are written as they are, spaces included.
/// </summary>
/// <param name="options">The writer options; only the style of names and values applies.</param>
public sealed class RecutilsRecordWriter(RecordWriterOptions options) : IRecordWriter
{
    private readonly FieldTextStyle fieldText = options.FieldText;

    /// <inheritdoc/>
    public void WriteRecord(MillerMap record, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(output);
        foreach (KeyValuePair<string, MillerValue> field in record)
        {
            output.Write(this.fieldText.Name(field.Key));
            output.Write(": ");
            output.Write(this.fieldText.Value(FieldValueText.Of(field.Value)).Replace("\n", "\n+ ", StringComparison.Ordinal));
            output.Write('\n');
        }

        output.Write('\n');
    }

    /// <inheritdoc/>
    public void EndOfStream(TextWriter output)
    {
    }
}
