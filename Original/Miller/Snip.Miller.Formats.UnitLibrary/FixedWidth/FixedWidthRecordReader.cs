using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Pprint;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.FixedWidth;

/// <summary>Reads PPRINT input as columns of fixed width (<c>--fixed</c>, <c>--fw</c>), so that names and values may hold spaces: blocks of a header line and data lines, parted by empty lines. Lines of only <c>-</c>, <c>=</c>, <c>─</c> and spaces are skipped, and <c>-</c> is a value like any other.</summary>
public sealed class FixedWidthRecordReader : IHeaderRecordReader
{
    private readonly TableRowReader rows;

    /// <summary>Initializes a new instance of the <see cref="FixedWidthRecordReader"/> class.</summary>
    /// <param name="options">The reader options; the field separator is not used.</param>
    /// <param name="table">The header options.</param>
    /// <param name="columns">The columns, shared by the readers of all of a run's inputs.</param>
    /// <param name="barredInput">Whether the input was also said to be a barred table (<c>--barred-input</c>), which Miller refuses.</param>
    /// <exception cref="MillerFormatException">The input is barred, or a separator regular expression does not parse.</exception>
    public FixedWidthRecordReader(RecordReaderOptions options, TableReaderOptions table, FixedWidthColumns columns, bool barredInput)
    {
        ArgumentNullException.ThrowIfNull(columns);
        if (barredInput)
        {
            throw new MillerFormatException("mlr: --fixed or --fw not allowed with barred input");
        }

        ReaderSettings settings = ReaderSettings.Resolve(options, PprintFormat.Separators);
        TableRowFormat format = new(
            "fixed-width",
            line => IsRule(line) ? null : columns.Split(line),
            EmptyValueText: null,
            DropsByteOrderMark: false,
            BlockEnded: columns.Forget);
        this.rows = new TableRowReader(options, settings, table, format);
    }

    /// <inheritdoc/>
    public IReadOnlyList<string>? HeaderFieldNames => this.rows.HeaderFieldNames;

    /// <inheritdoc/>
    public IEnumerable<MillerMap> ReadRecords(TextReader input, TextWriter commentOutput) => this.rows.ReadRecords(input, commentOutput);

    private static bool IsRule(string line) => line.AsSpan().TrimStart("-=─ ").IsEmpty;
}
