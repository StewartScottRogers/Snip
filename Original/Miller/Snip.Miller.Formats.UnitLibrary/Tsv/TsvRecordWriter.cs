using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Json;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Tsv;

/// <summary>Writes TSV as mlr 6.24.0 does: the first record's names as the header line, unless the output is headerless, then each record's values with TSV's backslash escapes, filled with empty values up to the header's width. A record whose names do not match the header's over their common length is a schema change and fails.</summary>
public sealed class TsvRecordWriter : IRecordWriter
{
    private const string FieldSeparator = "\t";
    private readonly string recordSeparator;
    private readonly FieldTextStyle fieldText;
    private readonly bool headerlessOutput;
    private List<string>? header;

    /// <summary>Initializes a new instance of the <see cref="TsvRecordWriter"/> class.</summary>
    /// <param name="options">The writer options; TSV accepts no field separator but a tab and no record separator but a line feed or a carriage return and line feed.</param>
    /// <param name="headerlessOutput">Whether the header line is left out (<c>--headerless-tsv-output</c>, <c>--headerless-csv-output</c>, <c>--ho</c>).</param>
    /// <exception cref="MillerFormatException">The options change the field separator, or name a record separator TSV does not accept.</exception>
    public TsvRecordWriter(RecordWriterOptions options, bool headerlessOutput)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.FieldSeparator is not (null or FieldSeparator))
        {
            throw new MillerFormatException("mlr: for TSV, OFS cannot be altered");
        }

        this.recordSeparator = options.RecordSeparator ?? TsvFormat.Separators.RecordSeparator;
        if (!TsvFormat.IsLineEnding(this.recordSeparator))
        {
            throw new MillerFormatException("mlr: for TSV, ORS must be newline or carriage-return/newline");
        }

        this.headerlessOutput = headerlessOutput;
        this.fieldText = options.FieldText;
    }

    /// <inheritdoc/>
    /// <exception cref="MillerFormatException">The record's names differ from the header's over their common length.</exception>
    public void WriteRecord(MillerMap record, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(output);
        List<string> names = [.. record.Select(field => field.Key)];
        if (this.header is null)
        {
            this.header = names;
            this.WriteHeader(names, output);
        }
        else if (!SharesPrefix(this.header, names))
        {
            throw new MillerFormatException(
                $"mlr: TSV schema change: first keys \"{string.Join(FieldSeparator, this.header)}\"; current keys \"{string.Join(FieldSeparator, names)}\"\nmlr: exiting due to data error");
        }

        List<string> values = [.. record.Select(field => this.fieldText.Value(TsvFieldCodec.Encode(FieldValueText.Of(field.Value))))];
        while (values.Count < this.header.Count)
        {
            values.Add(string.Empty);
        }

        WriteLine(values, output, this.recordSeparator);
    }

    /// <inheritdoc/>
    public void EndOfStream(TextWriter output)
    {
    }

    private static bool SharesPrefix(List<string> first, List<string> second)
    {
        int common = Math.Min(first.Count, second.Count);
        for (int index = 0; index < common; index++)
        {
            if (!string.Equals(first[index], second[index], StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    private static void WriteLine(IEnumerable<string> fields, TextWriter output, string recordSeparator)
    {
        output.Write(string.Join(FieldSeparator, fields));
        output.Write(recordSeparator);
    }

    private void WriteHeader(List<string> names, TextWriter output)
    {
        if (!this.headerlessOutput)
        {
            WriteLine(names.Select(name => this.fieldText.Name(TsvFieldCodec.Encode(name))), output, this.recordSeparator);
        }
    }
}
