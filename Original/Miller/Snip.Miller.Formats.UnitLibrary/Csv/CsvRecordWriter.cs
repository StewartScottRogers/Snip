using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Json;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Csv;

/// <summary>
/// Writes CSV as mlr 6.24.0 does: the first record's names are the header; a later record's names must match the
/// header where both have one, its missing trailing fields are written empty and its extra ones as they are; a field
/// holding the separator, a double quote, a carriage return or a line feed is written in double quotes.
/// </summary>
public sealed class CsvRecordWriter : IRecordWriter
{
    private readonly WriterSeparators separators;
    private readonly CsvWriterOptions csvOptions;
    private readonly FieldTextStyle fieldText;
    private readonly char[] quoteTriggers;
    private List<string>? header;

    /// <summary>Initializes a new instance of the <see cref="CsvRecordWriter"/> class.</summary>
    /// <param name="options">The writer options; the field separator must be one byte and the record separator a line feed or carriage return and line feed.</param>
    /// <param name="csvOptions">The CSV options.</param>
    /// <exception cref="MillerFormatException">A separator breaks CSV's rules.</exception>
    public CsvRecordWriter(RecordWriterOptions options, CsvWriterOptions csvOptions)
    {
        ArgumentNullException.ThrowIfNull(csvOptions);
        WriterSeparators resolved = WriterSeparators.Resolve(options, CsvFormat.Separators);
        char fieldSeparator = SeparatorNames.OneByteCharacter(resolved.Field)
            ?? throw new MillerFormatException("mlr: for CSV, OFS can only be a single character");
        this.separators = resolved with { Field = fieldSeparator.ToString() };

        if (this.separators.Record is not ("\n" or "\r\n"))
        {
            throw new MillerFormatException("mlr: for CSV, ORS must be newline or carriage-return/newline");
        }

        this.csvOptions = csvOptions;
        this.fieldText = options.FieldText;
        this.quoteTriggers = [fieldSeparator, '"', '\r', '\n'];
    }

    /// <inheritdoc/>
    /// <exception cref="MillerFormatException">A name differs from the header's name at the same position: Miller's schema change error and its exit line, joined by a line feed.</exception>
    public void WriteRecord(MillerMap record, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(output);
        if (this.header is null)
        {
            this.header = [.. record.Names];
            if (!this.csvOptions.HeaderlessOutput)
            {
                this.WriteLine(this.header, this.header.Count, this.fieldText.Name, output);
            }
        }
        else
        {
            this.CheckNames(record.Names);
        }

        List<string> values = [];
        foreach (KeyValuePair<string, MillerValue> field in record)
        {
            values.Add(FieldValueText.Of(field.Value));
        }

        this.WriteLine(values, Math.Max(values.Count, this.header.Count), this.fieldText.Value, output);
    }

    /// <inheritdoc/>
    public void EndOfStream(TextWriter output)
    {
    }

    private void CheckNames(IReadOnlyList<string> names)
    {
        List<string> first = this.header!;
        for (int index = 0; index < Math.Min(names.Count, first.Count); index++)
        {
            if (!string.Equals(names[index], first[index], StringComparison.Ordinal))
            {
                string separator = this.separators.Field;
                throw new MillerFormatException(
                    $"mlr: CSV schema change: first keys \"{string.Join(separator, first)}\"; current keys \"{string.Join(separator, names)}\"\nmlr: exiting due to data error");
            }
        }
    }

    private void WriteLine(List<string> cells, int count, Func<string, string> style, TextWriter output)
    {
        for (int index = 0; index < count; index++)
        {
            if (index > 0)
            {
                output.Write(this.separators.Field);
            }

            output.Write(style(this.Quoted(index < cells.Count ? cells[index] : string.Empty)));
        }

        output.Write(this.separators.Record);
    }

    /// <summary>Gives a cell in double quotes when it needs them, which is decided once its control characters are text.</summary>
    private string Quoted(string cell)
    {
        string text = this.fieldText.WithoutControls(cell);
        return this.csvOptions.QuoteAll || text.IndexOfAny(this.quoteTriggers) >= 0
            ? "\"" + text.Replace("\"", "\"\"", StringComparison.Ordinal) + "\""
            : text;
    }
}
