using Snip.Miller.Records;

namespace Snip.Miller.Formats.Abstractions;

/// <summary>Reads records that are each one piece of the input between record separators, handling comment lines before a format parses the rest.</summary>
internal sealed class LineRecordReader
{
    private readonly ReaderSettings settings;
    private readonly Func<string, MillerMap> parseLine;

    /// <summary>Initializes a new instance of the <see cref="LineRecordReader"/> class.</summary>
    /// <param name="settings">The resolved settings.</param>
    /// <param name="parseLine">Parses one record's text, which is not a comment, without its record separator.</param>
    public LineRecordReader(ReaderSettings settings, Func<string, MillerMap> parseLine)
    {
        this.settings = settings;
        this.parseLine = parseLine;
    }

    /// <summary>Reads the records of one input, lazily.</summary>
    /// <param name="input">The input text.</param>
    /// <param name="commentOutput">Where passed comment lines go.</param>
    /// <returns>The records.</returns>
    /// <exception cref="MillerFormatException">The record separator is empty.</exception>
    public IEnumerable<MillerMap> ReadRecords(TextReader input, TextWriter commentOutput)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(commentOutput);
        IEnumerable<string> lines = RecordTextSplitter.Split(input, this.settings.RecordSeparator);
        return this.ParseLines(lines, commentOutput);
    }

    private IEnumerable<MillerMap> ParseLines(IEnumerable<string> lines, TextWriter commentOutput)
    {
        foreach (string line in lines)
        {
            if (!this.IsComment(line))
            {
                yield return this.parseLine(line);
            }
            else if (this.settings.Comments == CommentHandling.Pass)
            {
                commentOutput.Write(line);
                commentOutput.Write('\n');
            }
        }
    }

    private bool IsComment(string line) =>
        this.settings.Comments != CommentHandling.None && line.StartsWith(this.settings.CommentPrefix, StringComparison.Ordinal);
}
