using System.Diagnostics.CodeAnalysis;
using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Csv;

/// <summary>
/// Reads CSV-lite as mlr 6.24.0 does: each line is split at the field separator with no quote handling; an empty
/// line ends a block, and the next line starts a new one with its own header (a schema change); a data line must
/// have as many fields as its header unless ragged input is allowed.
/// </summary>
public sealed class CsvLiteRecordReader : IHeaderRecordReader
{
    private readonly ReaderSettings settings;
    private readonly CsvReaderOptions csvOptions;
    private readonly CsvRecordBuilder builder;
    private readonly HeaderFieldNames headerFieldNames;

    /// <summary>Initializes a new instance of the <see cref="CsvLiteRecordReader"/> class.</summary>
    /// <param name="options">The reader options.</param>
    /// <param name="csvOptions">The CSV options; <see cref="CsvReaderOptions.LazyQuotes"/> does not apply.</param>
    /// <exception cref="MillerFormatException">A separator regular expression does not parse.</exception>
    public CsvLiteRecordReader(RecordReaderOptions options, CsvReaderOptions csvOptions)
    {
        ArgumentNullException.ThrowIfNull(csvOptions);
        this.settings = ReaderSettings.Resolve(options, CsvFormat.Separators);
        this.csvOptions = csvOptions;
        this.builder = new CsvRecordBuilder(this.settings, csvOptions.AllowRaggedInput, fillShortWithEmpty: true, "line");
        this.headerFieldNames = new HeaderFieldNames(this.settings);
    }

    /// <inheritdoc/>
    public IReadOnlyList<string>? HeaderFieldNames => this.headerFieldNames.Current;

    /// <inheritdoc/>
    public IEnumerable<MillerMap> ReadRecords(TextReader input, TextWriter commentOutput) => this.ReadRecords(input, commentOutput, CsvFormat.StandardInputName);

    /// <summary>Reads the records of one named input, lazily, in input order.</summary>
    /// <param name="input">The input text.</param>
    /// <param name="commentOutput">Where passed comment lines go.</param>
    /// <param name="fileName">The input's name, for Miller's header/data length mismatch error.</param>
    /// <returns>The records.</returns>
    /// <exception cref="MillerFormatException">The record separator is empty, or a data line's length differs from its header's.</exception>
    public IEnumerable<MillerMap> ReadRecords(TextReader input, TextWriter commentOutput, string fileName)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(commentOutput);
        ArgumentNullException.ThrowIfNull(fileName);
        return this.ReadAll(RecordTextSplitter.Split(input, this.settings.RecordSeparator), commentOutput, fileName);
    }

    private IEnumerable<MillerMap> ReadAll(IEnumerable<string> lines, TextWriter commentOutput, string fileName)
    {
        CsvLiteInput state = new(this, commentOutput, fileName);
        foreach (string line in lines)
        {
            MillerMap? record = state.ReadLine(line);
            if (record is not null)
            {
                yield return record;
            }
        }
    }

    private bool TakeComment(string line, TextWriter commentOutput)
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

    /// <summary>One input's position and current block header.</summary>
    private sealed class CsvLiteInput(CsvLiteRecordReader reader, TextWriter commentOutput, string fileName)
    {
        private IReadOnlyList<string>? header;
        private long lineNumber;

        /// <summary>Reads one line: a comment, a block's end, a header or a record.</summary>
        /// <param name="text">The line.</param>
        /// <returns>The record, or <see langword="null"/> when the line holds none.</returns>
        public MillerMap? ReadLine(string text)
        {
            this.lineNumber++;
            string line = this.lineNumber == 1 ? CsvFormat.WithoutByteOrderMark(text) : text;
            if (line.Length == 0)
            {
                this.header = null;
                return null;
            }

            return reader.TakeComment(line, commentOutput) ? null : this.ReadFields(reader.settings.Fields.Split(line));
        }

        private MillerMap? ReadFields(List<string> values)
        {
            if (this.header is null && !reader.csvOptions.ImplicitHeader)
            {
                this.StartBlock(values);
                return null;
            }

            if (this.header is null)
            {
                this.StartBlock(CsvRecordBuilder.PositionalHeader(values.Count));
            }

            return reader.builder.Build(this.header, values, fileName, this.lineNumber);
        }

        [MemberNotNull(nameof(header))]
        private void StartBlock(List<string> names)
        {
            this.header = names;
            reader.headerFieldNames.Take(names);
        }
    }
}
