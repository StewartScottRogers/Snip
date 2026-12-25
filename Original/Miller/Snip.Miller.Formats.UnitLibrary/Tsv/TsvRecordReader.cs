using System.Globalization;
using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Tsv;

/// <summary>Reads TSV as mlr 6.24.0 does: the first line names the fields (taken as written, without decoding escapes), each later line is a record whose fields have their backslash escapes decoded; a data line must have as many fields as the header unless ragged input is allowed; an empty line has no fields.</summary>
public sealed class TsvRecordReader : IHeaderRecordReader
{
    private readonly ReaderSettings settings;
    private readonly TsvInputOptions tsvOptions;
    private readonly bool passesOverTrivialLines;
    private readonly HeaderFieldNames headerFieldNames;

    /// <summary>Initializes a new instance of the <see cref="TsvRecordReader"/> class.</summary>
    /// <param name="options">The main reader options; TSV accepts no field separator but a tab, no field separator regular expression, and no record separator but a line feed or a carriage return and line feed.</param>
    /// <param name="tsvOptions">The TSV reader's own options.</param>
    /// <exception cref="MillerFormatException">The options change the field or record separator.</exception>
    public TsvRecordReader(RecordReaderOptions options, TsvInputOptions tsvOptions)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(tsvOptions);
        RefuseAlteredSeparators(options);
        this.settings = ReaderSettings.Resolve(options, TsvFormat.Separators);
        this.tsvOptions = tsvOptions;
        this.headerFieldNames = new HeaderFieldNames(this.settings);

        // mlr never passes over a line under an implicit header.
        this.passesOverTrivialLines = tsvOptions is { SkipTrivialLines: true, AllowRaggedInput: false, ImplicitHeader: false };
    }

    /// <inheritdoc/>
    public IReadOnlyList<string>? HeaderFieldNames => this.headerFieldNames.Current;

    /// <inheritdoc/>
    public IEnumerable<MillerMap> ReadRecords(TextReader input, TextWriter commentOutput) =>
        this.ReadRecords(input, commentOutput, TsvFormat.StandardInputName);

    /// <summary>Reads the records of one named input, lazily, in input order.</summary>
    /// <param name="input">The input text.</param>
    /// <param name="commentOutput">Where passed comment lines go.</param>
    /// <param name="fileName">The input's name, as Miller's length mismatch error gives it: the file name as given, or <see cref="TsvFormat.StandardInputName"/>.</param>
    /// <returns>The records.</returns>
    /// <exception cref="MillerFormatException">A data line's field count differs from the header's and ragged input is not allowed.</exception>
    public IEnumerable<MillerMap> ReadRecords(TextReader input, TextWriter commentOutput, string fileName)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(commentOutput);
        ArgumentNullException.ThrowIfNull(fileName);
        return this.ParseLines(RecordTextSplitter.Split(input, this.settings.RecordSeparator), commentOutput, fileName);
    }

    private IEnumerable<MillerMap> ParseLines(IEnumerable<string> lines, TextWriter commentOutput, string fileName)
    {
        ReadPosition position = new(fileName);
        foreach (string line in lines)
        {
            MillerMap? record = this.ParseLine(line, position, commentOutput);
            if (record is not null)
            {
                yield return record;
            }
        }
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

    /// <summary>Refuses a field separator other than a tab, a field separator regular expression, and a record separator other than a line ending, with Miller's messages.</summary>
    private static void RefuseAlteredSeparators(RecordReaderOptions options)
    {
        if (options.FieldSeparatorRegex is not null || !string.Equals(options.FieldSeparator ?? "\t", "\t", StringComparison.Ordinal))
        {
            throw new MillerFormatException("mlr: for TSV, IFS cannot be altered");
        }

        if (!TsvFormat.IsLineEnding(options.RecordSeparator ?? "\n"))
        {
            throw new MillerFormatException("mlr: for TSV, IRS cannot be altered; LF vs CR/LF is autodetected");
        }
    }

    /// <summary>Takes one line: counts it, takes the header from it, or gives its record; <see langword="null"/> for a comment, a skipped empty line, the header line or a line passed over.</summary>
    private MillerMap? ParseLine(string line, ReadPosition position, TextWriter commentOutput)
    {
        position.LineNumber++;
        if (!this.IsDataLine(line, commentOutput))
        {
            return null;
        }

        List<string> fields = this.SplitFields(line);
        if (position.Header is null)
        {
            position.Header = this.tsvOptions.ImplicitHeader ? PositionalNames(fields.Count) : fields;
            this.headerFieldNames.Take(position.Header);
            return this.tsvOptions.ImplicitHeader ? this.ReadDataLine(position.Header, fields, position) : null;
        }

        return this.ReadDataLine(position.Header, fields, position);
    }

    /// <summary>Gives a data line's record, or <see langword="null"/> for a line of empty fields that is passed over rather than failing for its length. It still counts as a line.</summary>
    private MillerMap? ReadDataLine(List<string> header, List<string> fields, ReadPosition position) =>
        this.passesOverTrivialLines && fields.Count != header.Count && fields.TrueForAll(field => field.Length == 0)
            ? null
            : this.BuildRecord(header, fields, position.FileName, position.LineNumber);

    /// <summary>Tells whether a line is a header or data line: a comment line is passed or skipped, and an empty line is skipped under an implicit header.</summary>
    private bool IsDataLine(string line, TextWriter commentOutput)
    {
        if (this.settings.Comments == CommentHandling.None || !line.StartsWith(this.settings.CommentPrefix, StringComparison.Ordinal))
        {
            return !(this.tsvOptions.ImplicitHeader && line.Length == 0);
        }

        if (this.settings.Comments == CommentHandling.Pass)
        {
            commentOutput.Write(line);
            commentOutput.Write('\n');
        }

        return false;
    }

    private List<string> SplitFields(string line) => line.Length == 0 ? [] : this.settings.Fields.Split(line);

    private MillerMap BuildRecord(List<string> header, List<string> fields, string fileName, int lineNumber)
    {
        if (fields.Count != header.Count && !this.tsvOptions.AllowRaggedInput)
        {
            throw new MillerFormatException(string.Create(
                CultureInfo.InvariantCulture,
                $"mlr: TSV header/data length mismatch {header.Count} != {fields.Count} at filename {fileName} line {lineNumber}"));
        }

        MillerMap record = new();
        int width = Math.Max(header.Count, fields.Count);
        for (int index = 0; index < width; index++)
        {
            string name = index < header.Count ? header[index] : ReaderSettings.PositionalName(index);
            string text = index < fields.Count ? TsvFieldCodec.Decode(fields[index]) : string.Empty;
            this.settings.PutField(record, name, this.settings.InferValue(text));
        }

        return record;
    }

    /// <summary>Where one read has got to: the input's name, the header once read, and the number of the last line taken.</summary>
    /// <param name="fileName">The input's name.</param>
    private sealed class ReadPosition(string fileName)
    {
        /// <summary>Gets the input's name.</summary>
        public string FileName { get; } = fileName;

        /// <summary>Gets or sets the header's field names, once read.</summary>
        public List<string>? Header { get; set; }

        /// <summary>Gets or sets the number of the last line taken, from 1, comment lines included.</summary>
        public int LineNumber { get; set; }
    }
}
