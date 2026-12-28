using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Json;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Dcf;

/// <summary>
/// Writes DCF as mlr 6.24.0 does: a <c>Name: value</c> line for each field and an empty line after each record. An array's items
/// are joined with <c>, </c>, a map is its multi-line JSON, and each later line of a value starts with a space.
/// </summary>
/// <param name="options">The writer options; only the style of names and values applies.</param>
public sealed class DcfRecordWriter(RecordWriterOptions options) : IRecordWriter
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
            output.Write(this.fieldText.Value(ValueText(field.Value)).Replace("\n", "\n ", StringComparison.Ordinal));
            output.Write('\n');
        }

        output.Write('\n');
    }

    /// <inheritdoc/>
    public void EndOfStream(TextWriter output)
    {
    }

    private static string ValueText(MillerValue value) => value.Kind == MillerValueKind.Array
        ? string.Join(", ", value.ArrayValue.Select(FieldValueText.Of))
        : FieldValueText.Of(value);
}
