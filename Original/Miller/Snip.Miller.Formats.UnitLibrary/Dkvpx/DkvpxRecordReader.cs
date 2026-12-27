using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Dkvpx;

/// <summary>
/// Reads DKVPX as mlr 6.24.0 does (see <see cref="DkvpxRecordBuilder"/>): an empty line is an empty record, a quote left
/// open takes the rest of the input without an error, and comment lines are left out, also under <c>--pass-comments</c>.
/// </summary>
public sealed class DkvpxRecordReader : IRecordReader
{
    private readonly DkvpxReaderSeparators separators;

    /// <summary>Initializes a new instance of the <see cref="DkvpxRecordReader"/> class.</summary>
    /// <param name="options">The reader options.</param>
    /// <exception cref="MillerFormatException">A separator is not one the reader takes.</exception>
    public DkvpxRecordReader(RecordReaderOptions options) => this.separators = DkvpxReaderSeparators.Resolve(options);

    /// <summary>Gets the most characters a line, a name or a value may hold.</summary>
    internal int LongestText { get; init; } = RecordTextLimit.LongestText;

    /// <inheritdoc/>
    public IEnumerable<MillerMap> ReadRecords(TextReader input, TextWriter commentOutput)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(commentOutput);
        return this.ReadFrom(new DkvpxLineReader(input, this.LongestText));
    }

    private IEnumerable<MillerMap> ReadFrom(DkvpxLineReader lines)
    {
        while (lines.ReadLine() is { } line)
        {
            if (!this.IsComment(line))
            {
                yield return this.ReadRecord(line, lines);
            }
        }
    }

    private MillerMap ReadRecord(string firstLine, DkvpxLineReader lines)
    {
        DkvpxRecordBuilder builder = new(this.separators, this.LongestText);
        string? line = firstLine;
        while (line is not null && !builder.TakeLine(line))
        {
            line = lines.ReadLine();
        }

        return builder.Finish();
    }

    private bool IsComment(string line) =>
        this.separators.CommentPrefix is { } prefix && line.StartsWith(prefix, StringComparison.Ordinal) && line != "\n";
}
