using System.Text;
using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Csv;

/// <summary>
/// Reads CSV as mlr 6.24.0 does: the first record is the header unless the header is implicit; fields in double
/// quotes may span lines; a data record must have as many fields as the header unless ragged input is allowed;
/// comment lines are taken only where a record starts, and so is a record whose first field, once parsed, starts with
/// the comment prefix.
/// </summary>
public sealed class CsvRecordReader : IHeaderRecordReader
{
    private const string PassedCommentWithManyFields = "Internal coding error detected at file record_reader_csv.go line 420";

    private readonly RecordReaderOptions options;
    private readonly CsvReaderOptions csvOptions;
    private readonly char separator;
    private readonly CsvRecordBuilder builder;
    private readonly HeaderFieldNames headerFieldNames;
    private readonly bool passesOverTrivialRows;

    /// <summary>Initializes a new instance of the <see cref="CsvRecordReader"/> class.</summary>
    /// <param name="options">The reader options; the field separator must be one byte, the record separator a line feed, and the comment prefix one ASCII character.</param>
    /// <param name="csvOptions">The CSV options.</param>
    /// <exception cref="MillerFormatException">The field separator is not one byte, or the record separator is not a line feed or carriage return and line feed, or the comment prefix is not one byte of UTF-8.</exception>
    public CsvRecordReader(RecordReaderOptions options, CsvReaderOptions csvOptions)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(csvOptions);
        this.separator = FieldSeparatorOf(options);
        CheckCommentPrefix(options.CommentPrefix);
        this.options = options;
        this.csvOptions = csvOptions;
        this.passesOverTrivialRows = csvOptions is { SkipTrivialLines: true, AllowRaggedInput: false };
        ReaderSettings settings = ReaderSettings.Resolve(options with { FieldSeparatorRegex = null, PairSeparatorRegex = null }, CsvFormat.Separators);
        this.builder = new CsvRecordBuilder(settings, csvOptions.AllowRaggedInput, fillShortWithEmpty: false, "row");
        this.headerFieldNames = new HeaderFieldNames(settings);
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
    /// <exception cref="MillerFormatException">The input breaks CSV's rules.</exception>
    public IEnumerable<MillerMap> ReadRecords(TextReader input, TextWriter commentOutput, string fileName)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(commentOutput);
        ArgumentNullException.ThrowIfNull(fileName);
        LineBatches batches = new(this.options);
        CsvInput state = new(this, commentOutput, fileName);
        return batches.ReadRecords(this.ReadRows(new CsvFieldReader(input, this.separator, this.csvOptions), batches), state.ReadRow);
    }

    private static char FieldSeparatorOf(RecordReaderOptions options)
    {
        string fieldSeparator = options.FieldSeparator ?? CsvFormat.Separators.FieldSeparator;
        char separator = SeparatorNames.OneByteCharacter(fieldSeparator)
            ?? throw new MillerFormatException("mlr: for CSV, IFS can only be a single character");
        CheckRecordSeparator(options.RecordSeparator);
        return separator;
    }

    private static void CheckRecordSeparator(string? recordSeparator)
    {
        if (recordSeparator is not (null or "\n" or "\r\n"))
        {
            throw new MillerFormatException("mlr: for CSV, IRS cannot be altered; LF vs CR/LF is autodetected");
        }
    }

    /// <summary>Refuses a comment prefix that is not one byte, as Miller counts it: an empty one and a single non-ASCII character fail too.</summary>
    private static void CheckCommentPrefix(string commentPrefix)
    {
        if (MillerTextEncoding.Instance.GetByteCount(commentPrefix) != 1)
        {
            throw new MillerFormatException("mlr: for CSV, the comment prefix must be a single character");
        }
    }

    /// <summary>Splits the input into rows, each comment line a row of its own.</summary>
    private IEnumerable<CsvRow> ReadRows(CsvFieldReader reader, LineBatches batches)
    {
        while (this.NextRow(reader, batches) is { } row)
        {
            yield return row;
        }
    }

    /// <summary>
    /// Reads the next row, or gives <see langword="null"/> at the end. An error that ends the input is thrown, unless its batch is already lost: mlr splits a batch into rows
    /// before it looks at their lengths, so the wrong length is then the later error, which is the one it reports.
    /// </summary>
    private CsvRow? NextRow(CsvFieldReader reader, LineBatches batches)
    {
        try
        {
            string? line = reader.ReadLine();
            if (line is null)
            {
                return null;
            }

            return this.IsComment(line) ? new CsvRow(line, []) : new CsvRow(null, reader.ParseRecord(line));
        }
        catch (MillerFormatException) when (batches.LosesNextLine)
        {
            return null;
        }
    }

    /// <summary>Tells whether a data row yields no record rather than the length mismatch error. It still counts as a row.</summary>
    private bool IsPassedOver(IReadOnlyList<string> header, List<string> values) =>
        this.passesOverTrivialRows && values.Count != header.Count && values.TrueForAll(value => value.Length == 0);

    private void PassComment(string text, TextWriter commentOutput)
    {
        if (this.options.Comments == CommentHandling.Pass)
        {
            commentOutput.Write(text);
        }
    }

    /// <summary>
    /// Takes a record whose line did not start with the comment prefix but whose first field does, after its quotes or
    /// leading space went. Miller passes such a comment on without a line feed, and ends its whole program when it has more than one field.
    /// </summary>
    private bool TakeCommentRecord(List<string> values, TextWriter commentOutput)
    {
        if (!this.IsComment(values[0]))
        {
            return false;
        }

        if (this.options.Comments == CommentHandling.Pass && values.Count > 1)
        {
            throw new MillerFormatException(PassedCommentWithManyFields) { StopsTheRunAtOnce = true };
        }

        this.PassComment(values[0], commentOutput);
        return true;
    }

    private bool IsComment(string text) =>
        this.options.Comments != CommentHandling.None && text.StartsWith(this.options.CommentPrefix, StringComparison.Ordinal);

    /// <summary>One row of the input.</summary>
    /// <param name="CommentLine">The line with its line feed when it is a comment, else <see langword="null"/>.</param>
    /// <param name="Values">The fields of a row that is not a comment line.</param>
    private sealed record CsvRow(string? CommentLine, List<string> Values);

    /// <summary>One input's position and header.</summary>
    private sealed class CsvInput(CsvRecordReader reader, TextWriter commentOutput, string fileName)
    {
        private IReadOnlyList<string>? header;
        private long rowNumber;

        /// <summary>Reads one row: a comment, the header or a record.</summary>
        /// <param name="row">The row.</param>
        /// <returns>The record, or <see langword="null"/> when the row holds none.</returns>
        public MillerMap? ReadRow(CsvRow row)
        {
            if (row.CommentLine is not null)
            {
                reader.PassComment(row.CommentLine, commentOutput);
                return null;
            }

            return reader.TakeCommentRecord(row.Values, commentOutput) ? null : this.ReadValues(row.Values);
        }

        private MillerMap? ReadValues(List<string> values)
        {
            this.rowNumber++;
            if (this.header is null)
            {
                this.header = reader.csvOptions.ImplicitHeader ? CsvRecordBuilder.PositionalHeader(values.Count) : values;
                reader.headerFieldNames.Take(this.header);
                if (!reader.csvOptions.ImplicitHeader)
                {
                    return null;
                }
            }

            return reader.IsPassedOver(this.header, values) ? null : reader.builder.Build(this.header, values, fileName, this.rowNumber);
        }
    }
}
