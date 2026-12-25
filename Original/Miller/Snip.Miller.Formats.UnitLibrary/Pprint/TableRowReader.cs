using System.Globalization;
using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Pprint;

/// <summary>Reads blocks of a header line and data lines, as Miller's PPRINT, barred PPRINT, fixed-width PPRINT, box and Markdown readers do: an empty line ends a block, and the next line is a new header.</summary>
internal sealed class TableRowReader
{
    private const char ByteOrderMark = '\uFEFF';

    private readonly ReaderSettings settings;
    private readonly TableReaderOptions table;
    private readonly TableRowFormat format;
    private readonly HeaderFieldNames headerFieldNames;

    /// <summary>Initializes a new instance of the <see cref="TableRowReader"/> class.</summary>
    /// <param name="settings">The resolved reader settings.</param>
    /// <param name="table">The header options.</param>
    /// <param name="format">How the format splits a line into fields.</param>
    public TableRowReader(ReaderSettings settings, TableReaderOptions table, TableRowFormat format)
    {
        ArgumentNullException.ThrowIfNull(table);
        this.settings = settings;
        this.table = table;
        this.format = format;
        this.headerFieldNames = new HeaderFieldNames(settings);
    }

    /// <summary>Gets the field names of the last header read so far (<see cref="IHeaderRecordReader.HeaderFieldNames"/>).</summary>
    public IReadOnlyList<string>? HeaderFieldNames => this.headerFieldNames.Current;

    /// <summary>Reads the records of one input, lazily.</summary>
    /// <param name="input">The input text.</param>
    /// <param name="commentOutput">Where passed comment lines go.</param>
    /// <returns>The records.</returns>
    /// <exception cref="MillerFormatException">The record separator is empty, or a data line's field count differs from its header's without ragged input allowed.</exception>
    public IEnumerable<MillerMap> ReadRecords(TextReader input, TextWriter commentOutput)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(commentOutput);
        return this.ReadLines(RecordTextSplitter.Split(input, this.settings.RecordSeparator), commentOutput);
    }

    private IEnumerable<MillerMap> ReadLines(IEnumerable<string> lines, TextWriter commentOutput)
    {
        BlockHeader header = new();
        int lineNumber = 0;
        foreach (string text in lines)
        {
            lineNumber++;
            string line = this.DropByteOrderMark(text, lineNumber);
            MillerMap? record = this.IsComment(line, commentOutput) ? null : this.ParseLine(line, lineNumber, header);
            if (record is not null)
            {
                yield return record;
            }
        }
    }

    /// <summary>Reads one line that is not a comment: an empty line ends the block, a border or separator line is skipped, and the block's first line is its header unless the header is implicit.</summary>
    /// <returns>The record, or <see langword="null"/> when the line holds none.</returns>
    private MillerMap? ParseLine(string line, int lineNumber, BlockHeader header)
    {
        if (line.Length == 0)
        {
            header.Names = null;
            this.format.BlockEnded?.Invoke();
            return null;
        }

        List<string>? fields = this.format.SplitRow(line);
        if (fields is null)
        {
            return null;
        }

        bool isHeaderLine = header.Names is null && !this.table.ImplicitHeader;
        header.Names = this.HeaderFor(header.Names, fields, lineNumber);
        return isHeaderLine ? null : this.BuildRecord(header.Names, fields);
    }

    private string DropByteOrderMark(string line, int lineNumber) =>
        lineNumber == 1 && this.format.DropsByteOrderMark && line.StartsWith(ByteOrderMark) ? line[1..] : line;

    /// <summary>Says whether the line is a comment, writing it to the comment output when comments pass.</summary>
    private bool IsComment(string line, TextWriter commentOutput)
    {
        if (this.settings.Comments == CommentHandling.None || !line.StartsWith(this.settings.CommentPrefix, StringComparison.Ordinal))
        {
            return false;
        }

        if (this.settings.Comments == CommentHandling.Pass)
        {
            commentOutput.Write(line);
            commentOutput.Write('\n');
        }

        return true;
    }

    /// <summary>Gives the block's header: a new one from this line when the block has none yet, else the current one once the line's field count is checked against it.</summary>
    private List<string> HeaderFor(List<string>? header, List<string> fields, int lineNumber)
    {
        if (header is null)
        {
            List<string> names = this.table.ImplicitHeader ? PositionalNames(fields.Count) : fields;
            this.headerFieldNames.Take(names);
            return names;
        }

        if (!this.table.AllowRaggedInput && header.Count != fields.Count)
        {
            throw new MillerFormatException(string.Create(
                CultureInfo.InvariantCulture,
                $"mlr: {this.format.DisplayName} header/data length mismatch {header.Count} != {fields.Count} at filename {this.table.FileName} line {lineNumber}"));
        }

        return header;
    }

    private static List<string> PositionalNames(int count)
    {
        List<string> names = new(count);
        for (int index = 0; index < count; index++)
        {
            names.Add(ReaderSettings.PositionalName(index));
        }

        return names;
    }

    /// <summary>Pairs the header with the fields: extra fields are named by position, and missing ones are empty.</summary>
    private MillerMap BuildRecord(List<string> header, List<string> fields)
    {
        MillerMap record = new();
        int shared = Math.Min(header.Count, fields.Count);
        for (int index = 0; index < shared; index++)
        {
            string field = fields[index] == this.format.EmptyValueText ? string.Empty : fields[index];
            this.settings.PutField(record, header[index], this.settings.InferValue(field));
        }

        for (int index = header.Count; index < fields.Count; index++)
        {
            this.settings.PutField(record, ReaderSettings.PositionalName(index), this.settings.InferValue(fields[index]));
        }

        for (int index = fields.Count; index < header.Count; index++)
        {
            this.settings.PutField(record, header[index], MillerValue.Empty);
        }

        return record;
    }

    /// <summary>The current block's field names, which an empty line clears.</summary>
    private sealed class BlockHeader
    {
        /// <summary>Gets or sets the field names, or <see langword="null"/> before the block's first line.</summary>
        public List<string>? Names { get; set; }
    }
}
