using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Pprint;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Markdown;

/// <summary>Reads Markdown tables: blocks of a header row and data rows, the cells between unescaped <c>|</c> bars, <c>\|</c> read as <c>|</c>; a separator row of only <c>|</c>, <c>-</c> and spaces is skipped.</summary>
public sealed class MarkdownRecordReader : IHeaderRecordReader
{
    private readonly TableRowReader rows;

    /// <summary>Initializes a new instance of the <see cref="MarkdownRecordReader"/> class.</summary>
    /// <param name="options">The reader options.</param>
    /// <param name="table">The header options.</param>
    /// <exception cref="MillerFormatException">A separator regular expression does not parse.</exception>
    public MarkdownRecordReader(RecordReaderOptions options, TableReaderOptions table)
    {
        ReaderSettings settings = ReaderSettings.Resolve(options, MarkdownFormat.Separators);
        TableRowFormat format = new("Markdown", TableRowSplitter.SplitMarkdownRow, EmptyValueText: null, DropsByteOrderMark: false);
        this.rows = new TableRowReader(options, settings, table, format);
    }

    /// <inheritdoc/>
    public IReadOnlyList<string>? HeaderFieldNames => this.rows.HeaderFieldNames;

    /// <inheritdoc/>
    public IEnumerable<MillerMap> ReadRecords(TextReader input, TextWriter commentOutput) => this.rows.ReadRecords(input, commentOutput);
}
