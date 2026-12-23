using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Json;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Csv;

/// <summary>
/// Writes CSV-lite as mlr 6.24.0 does: fields are written as they are, never quoted; when a record's names differ
/// from the last header, an empty line and a new header start a new block; an empty record ends the block with an
/// empty line, once.
/// </summary>
public sealed class CsvLiteRecordWriter : IRecordWriter
{
    private readonly WriterSeparators separators;
    private readonly FieldTextStyle fieldText;
    private readonly CsvWriterOptions csvOptions;
    private List<string>? lastNames;
    private bool needHeader = true;
    private bool justWroteEmptyLine;

    /// <summary>Initializes a new instance of the <see cref="CsvLiteRecordWriter"/> class.</summary>
    /// <param name="options">The writer options.</param>
    /// <param name="csvOptions">The CSV options; <see cref="CsvWriterOptions.QuoteAll"/> does not apply.</param>
    public CsvLiteRecordWriter(RecordWriterOptions options, CsvWriterOptions csvOptions)
    {
        ArgumentNullException.ThrowIfNull(csvOptions);
        this.separators = WriterSeparators.Resolve(options, CsvFormat.Separators);
        this.csvOptions = csvOptions;
        this.fieldText = options.FieldText;
    }

    /// <inheritdoc/>
    public void WriteRecord(MillerMap record, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(output);
        if (record.Count == 0)
        {
            this.EndBlock(output);
            return;
        }

        if (this.needHeader || !record.Names.SequenceEqual(this.lastNames!, StringComparer.Ordinal))
        {
            this.StartBlock(record.Names, output);
        }

        List<string> values = [];
        foreach (KeyValuePair<string, MillerValue> field in record)
        {
            values.Add(this.fieldText.Value(FieldValueText.Of(field.Value)));
        }

        this.WriteLine(values, output);
        this.justWroteEmptyLine = false;
    }

    /// <inheritdoc/>
    public void EndOfStream(TextWriter output)
    {
    }

    private void EndBlock(TextWriter output)
    {
        if (!this.justWroteEmptyLine)
        {
            output.Write(this.separators.Record);
        }

        this.justWroteEmptyLine = true;
        this.needHeader = true;
    }

    private void StartBlock(IReadOnlyList<string> names, TextWriter output)
    {
        if (this.lastNames is not null && !this.justWroteEmptyLine)
        {
            output.Write(this.separators.Record);
        }

        this.lastNames = [.. names];
        this.needHeader = false;
        if (!this.csvOptions.HeaderlessOutput)
        {
            this.WriteLine(this.lastNames.Select(this.fieldText.Name), output);
        }
    }

    private void WriteLine(IEnumerable<string> cells, TextWriter output)
    {
        output.Write(string.Join(this.separators.Field, cells));
        output.Write(this.separators.Record);
    }
}
