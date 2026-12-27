using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Pprint;

/// <summary>Reads PPRINT: blocks of a header line and data lines split at runs of spaces, where <c>-</c> is an empty value; or, with barred input, the cells between the bars of a bordered table.</summary>
public sealed class PprintRecordReader : IHeaderRecordReader
{
    private readonly TableRowReader rows;

    /// <summary>Initializes a new instance of the <see cref="PprintRecordReader"/> class.</summary>
    /// <param name="options">The reader options.</param>
    /// <param name="table">The header options.</param>
    /// <param name="barredInput">Whether the input is a barred table (<c>--barred-input</c>), whose cells lie between <c>|</c> whatever the field separator.</param>
    /// <exception cref="MillerFormatException">A separator regular expression does not parse.</exception>
    public PprintRecordReader(RecordReaderOptions options, TableReaderOptions table, bool barredInput)
    {
        ReaderSettings settings = ReaderSettings.Resolve(options, PprintFormat.Separators);
        TableRowFormat format = barredInput
            ? new TableRowFormat("PPRINT-barred", TableRowSplitter.SplitBarredRow, EmptyValueText: null, DropsByteOrderMark: false)
            : new TableRowFormat("CSV", settings.Fields.Split, EmptyValueText: "-", DropsByteOrderMark: true);
        this.rows = new TableRowReader(options, settings, table, format);
    }

    /// <inheritdoc/>
    public IReadOnlyList<string>? HeaderFieldNames => this.rows.HeaderFieldNames;

    /// <inheritdoc/>
    public IEnumerable<MillerMap> ReadRecords(TextReader input, TextWriter commentOutput) => this.rows.ReadRecords(input, commentOutput);
}
