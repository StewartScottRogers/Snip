using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.TopLevelLists;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Dcf;

/// <summary>
/// Reads DCF, the format of Debian control files, as mlr 6.24.0 does: each paragraph of <c>Name: value</c> lines is a record, a line
/// that starts with a space or tab continues the value before it, a line that starts with <c>#</c> is skipped whatever the comment
/// flags say, and an OpenPGP clearsigned input is read without its armour. The rules are those of <c>control.ParagraphReader</c> in
/// <c>pault.ag/go/debian</c> 0.21.4 (MIT, ADR-0526), reimplemented and measured. It reads no top-level list, but like the readers
/// that may, it gives its records a whole batch at a time and loses the batch in hand at an error.
/// </summary>
/// <param name="options">The reader options; only the size of a batch and the handling of repeated names apply.</param>
public sealed class DcfRecordReader(RecordReaderOptions options) : IListReadingRecordReader
{
    private static readonly FormatSeparatorDefaults Separators = new(",", ":", "\n", AllowRepeatFieldSeparator: false);

    private readonly ReaderSettings settings = ReaderSettings.Resolve(options, Separators);
    private readonly WholeRecordBatches batches = new(options.RecordsPerBatch);

    /// <inheritdoc/>
    public bool HasReadList => false;

    /// <inheritdoc/>
    public int LostRecordCount => this.batches.HeldCount;

    /// <inheritdoc/>
    public IEnumerable<MillerMap> ReadRecords(TextReader input, TextWriter commentOutput)
    {
        ArgumentNullException.ThrowIfNull(input);
        return this.batches.GiveOn(this.ReadParagraphs(DcfInputLines.Of(input)));
    }

    private static IEnumerable<string> ControlLines(IEnumerable<string> lines)
    {
        // The first line decides whether the input is signed, so it is put back in front of the rest.
        using IEnumerator<string> rest = lines.GetEnumerator();
        if (!rest.MoveNext())
        {
            yield break;
        }

        IEnumerable<string> all = From(rest);
        foreach (string line in DcfClearsignedText.Starts(rest.Current) ? DcfClearsignedText.Unwrap(all) : all)
        {
            yield return line;
        }
    }

    /// <summary>Gives the line an enumerator stands at and every one after it.</summary>
    private static IEnumerable<string> From(IEnumerator<string> lines)
    {
        do
        {
            yield return lines.Current;
        }
        while (lines.MoveNext());
    }

    /// <summary>Tells whether a line ends the paragraph, which an empty one does once a field is named; any other line is taken into it.</summary>
    private static bool Ends(DcfParagraph paragraph, string line)
    {
        if (line is "" or "\r")
        {
            return paragraph.HasFields;
        }

        ReadLine(paragraph, line);
        return false;
    }

    /// <summary>Takes a line that is not empty into the paragraph: a comment, a continuation or a field.</summary>
    private static void ReadLine(DcfParagraph paragraph, string line)
    {
        if (line.StartsWith('#'))
        {
            return;
        }

        if (line.StartsWith(' ') || line.StartsWith('\t'))
        {
            string text = line[1..].TrimEnd();
            paragraph.Continue(text == "." ? string.Empty : text);
            return;
        }

        int colon = line.IndexOf(':', StringComparison.Ordinal);
        if (colon < 0)
        {
            throw new MillerFormatException($"mlr: Bad line: '{line}\n' has no ':'");
        }

        paragraph.AddField(line[..colon].Trim(), line[(colon + 1)..].Trim());
    }

    private IEnumerable<MillerMap> ReadParagraphs(IEnumerable<string> lines)
    {
        DcfParagraph paragraph = new();

        // The empty line put after the input ends the last paragraph.
        foreach (string line in ControlLines(lines).Append(string.Empty))
        {
            if (Ends(paragraph, line))
            {
                yield return paragraph.ToRecord(this.settings);
                paragraph = new DcfParagraph();
            }
        }
    }
}
