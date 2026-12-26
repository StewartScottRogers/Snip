using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Pprint;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Box;

/// <summary>Reads Miller's box format, tables drawn with Unicode box characters: blocks of a header row and data rows, the cells between unescaped <c>│</c> bars, <c>\│</c> read as <c>│</c>; the rules above, between and below the rows are skipped wherever they stand.</summary>
public sealed class BoxRecordReader : IHeaderRecordReader
{
    private readonly TableRowReader rows;

    /// <summary>Initializes a new instance of the <see cref="BoxRecordReader"/> class.</summary>
    /// <param name="options">The reader options; the field separator is not used, as cells always lie between bars.</param>
    /// <param name="table">The header options.</param>
    /// <exception cref="MillerFormatException">A separator regular expression does not parse.</exception>
    public BoxRecordReader(RecordReaderOptions options, TableReaderOptions table)
    {
        ReaderSettings settings = ReaderSettings.Resolve(options, PprintFormat.Separators);
        TableRowFormat format = new("box", TableRowSplitter.SplitBoxRow, EmptyValueText: null, DropsByteOrderMark: false);
        this.rows = new TableRowReader(options, settings, table, format);
    }

    /// <inheritdoc/>
    public IReadOnlyList<string>? HeaderFieldNames => this.rows.HeaderFieldNames;

    /// <inheritdoc/>
    public IEnumerable<MillerMap> ReadRecords(TextReader input, TextWriter commentOutput) => this.rows.ReadRecords(input, commentOutput);
}
