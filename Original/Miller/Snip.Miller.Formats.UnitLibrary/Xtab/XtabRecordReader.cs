using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Xtab;

/// <summary>
/// Reads XTAB: each stanza of lines between blank lines is one record, each line one field, its name then its value
/// after the pair separator. Lines end at the field separator (<c>--ifs</c>); the record separator is not used.
/// Passed comment lines of a stanza go out, each followed by the field separator, before its record.
/// </summary>
public sealed class XtabRecordReader : IRecordReader
{
    private readonly ReaderSettings settings;
    private readonly string lineSeparator;
    private readonly XtabPairSplitter pairs;

    /// <summary>Initializes a new instance of the <see cref="XtabRecordReader"/> class.</summary>
    /// <param name="options">The reader options.</param>
    /// <exception cref="MillerFormatException">A separator regular expression does not parse.</exception>
    public XtabRecordReader(RecordReaderOptions options)
    {
        this.settings = ReaderSettings.Resolve(options, XtabFormat.Separators);
        this.lineSeparator = options.FieldSeparator ?? XtabFormat.Separators.FieldSeparator;
        this.pairs = options.PairSeparatorRegex is not null
            ? XtabPairSplitter.AtRegex(options.PairSeparatorRegex)
            : XtabPairSplitter.AtText(options.PairSeparator ?? XtabFormat.Separators.PairSeparator);
    }

    /// <inheritdoc/>
    public IEnumerable<MillerMap> ReadRecords(TextReader input, TextWriter commentOutput)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(commentOutput);
        IEnumerable<string> lines = RecordTextSplitter.Split(input, this.lineSeparator);
        return this.ReadStanzas(lines, commentOutput);
    }

    private IEnumerable<MillerMap> ReadStanzas(IEnumerable<string> lines, TextWriter commentOutput)
    {
        List<string> dataLines = [];
        List<string> commentLines = [];
        foreach (string line in lines)
        {
            if (this.IsComment(line))
            {
                this.KeepComment(line, commentLines);
            }
            else if (line.Length > 0)
            {
                dataLines.Add(line);
            }
            else if (dataLines.Count > 0)
            {
                yield return this.EndStanza(dataLines, commentLines, commentOutput);
            }
        }

        this.WriteComments(commentLines, commentOutput);
        if (dataLines.Count > 0)
        {
            yield return this.EndStanza(dataLines, commentLines, commentOutput);
        }
    }

    private MillerMap EndStanza(List<string> dataLines, List<string> commentLines, TextWriter commentOutput)
    {
        this.WriteComments(commentLines, commentOutput);
        MillerMap record = new();
        foreach (string line in dataLines)
        {
            (string name, string value) = this.pairs.Split(line);
            this.settings.PutField(record, name, this.settings.InferValue(value));
        }

        dataLines.Clear();
        return record;
    }

    private void WriteComments(List<string> commentLines, TextWriter commentOutput)
    {
        foreach (string line in commentLines)
        {
            commentOutput.Write(line);
            commentOutput.Write(this.lineSeparator);
        }

        commentLines.Clear();
    }

    private void KeepComment(string line, List<string> commentLines)
    {
        if (this.settings.Comments == CommentHandling.Pass)
        {
            commentLines.Add(line);
        }
    }

    private bool IsComment(string line) =>
        this.settings.Comments != CommentHandling.None && line.StartsWith(this.settings.CommentPrefix, StringComparison.Ordinal);
}
