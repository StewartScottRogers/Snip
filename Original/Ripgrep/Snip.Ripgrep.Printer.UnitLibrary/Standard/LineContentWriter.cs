using System.Globalization;
using System.Text;

namespace Snip.Ripgrep.Printer.Standard;

/// <summary>
/// Writes the content of one printed line as rg 16.0.0's standard printer does: each match in the match colour and the rest of a
/// matching line in the highlight colour, <c>--trim</c>, <c>-M</c> and <c>--max-columns-preview</c>, then the line terminator.
/// </summary>
/// <param name="output">The output written to.</param>
/// <param name="options">The printer options.</param>
internal sealed class LineContentWriter(PrinterOutput output, StandardPrinterOptions options)
{
    private bool inColourMatch;

    /// <summary>Writes a line without looking at its matches (rg's <c>write_line</c>).</summary>
    /// <param name="line">The line's bytes, with its terminator when it has one.</param>
    /// <param name="printed">What is known of the line.</param>
    public void WriteLine(ReadOnlySpan<byte> line, PrintedLine printed)
    {
        if (options.Trim)
        {
            line = line[TrimmedPrefixLength(line)..];
        }

        if (Exceeds(line.Length))
        {
            int index = 0;
            WriteExceeded(line, 0, line.Length, printed.RecordedMatches, ref index, printed);
            return;
        }

        output.Write(line);
        if (line.IsEmpty || line[^1] != options.LineTerminator)
        {
            output.Write(options.LineTerminator);
        }
    }

    /// <summary>Writes a line with the given matches coloured (rg's <c>write_colored_line</c>); without colour it is <see cref="WriteLine"/>.</summary>
    /// <param name="bytes">The bytes the matches index.</param>
    /// <param name="matches">The matches to colour.</param>
    /// <param name="printed">What is known of the line.</param>
    public void WriteColouredLine(ReadOnlySpan<byte> bytes, IReadOnlyList<MatchSpan> matches, PrintedLine printed)
    {
        if (options.Colours is null || options.Colours.Match.IsNone)
        {
            WriteLine(bytes, printed);
            return;
        }

        int index = 0;
        int start = options.Trim ? TrimmedPrefixLength(bytes) : 0;
        if (Exceeds(bytes.Length))
        {
            WriteExceeded(bytes, start, bytes.Length, matches, ref index, printed);
            return;
        }

        WriteColouredMatches(bytes, start, bytes.Length, matches, ref index, printed.IsContext);
        output.Write(options.LineTerminator);
    }

    /// <summary>Writes one of several lines with the parts of the matches in it coloured, and ends it.</summary>
    /// <param name="bytes">All the lines, which the matches index.</param>
    /// <param name="line">The line, with its terminator when it has one.</param>
    /// <param name="matches">The matches in all the lines.</param>
    /// <param name="index">The first match that may reach into the line; moved on for the next line.</param>
    /// <param name="printed">What is known of the lines.</param>
    public void WriteLineOfBlock(ReadOnlySpan<byte> bytes, Range line, IReadOnlyList<MatchSpan> matches, ref int index, PrintedLine printed)
    {
        int start = line.Start.Value;
        int end = line.End.Value;
        start += options.Trim ? TrimmedPrefixLength(bytes[start..end]) : 0;
        if (Exceeds(end - start))
        {
            WriteExceeded(bytes, start, end, matches, ref index, printed);
            return;
        }

        WriteColouredMatches(bytes, start, end, matches, ref index, printed.IsContext);
        output.Write(options.LineTerminator);
    }

    /// <summary>Writes a part of a match that lies within one line as a line of its own.</summary>
    /// <param name="bytes">All the lines, which the matches index.</param>
    /// <param name="part">The part.</param>
    /// <param name="matches">The matches in all the lines.</param>
    /// <param name="index">The match the part is of.</param>
    /// <param name="printed">What is known of the lines.</param>
    public void WritePartOfMatch(ReadOnlySpan<byte> bytes, Range part, IReadOnlyList<MatchSpan> matches, ref int index, PrintedLine printed)
    {
        if (Exceeds(part.End.Value - part.Start.Value))
        {
            WriteExceeded(bytes, part.Start.Value, part.End.Value, matches, ref index, printed);
            return;
        }

        output.WriteColoured(options.SpecsInUse.Match, bytes[part]);
        output.Write(options.LineTerminator);
    }

    /// <summary>Writes one of several lines with one match coloured, without the highlight colour, and ends it.</summary>
    /// <param name="bytes">All the lines, which the match indexes.</param>
    /// <param name="line">The line, with its terminator when it has one.</param>
    /// <param name="match">The match, which starts before the line ends.</param>
    /// <param name="printed">What is known of the lines.</param>
    /// <returns>Whether the line is short enough for <c>-M</c>, and so was written whole.</returns>
    public bool WriteLineOfMatch(ReadOnlySpan<byte> bytes, Range line, MatchSpan match, PrintedLine printed)
    {
        int end = line.End.Value - (bytes[line.End.Value - 1] == options.LineTerminator ? 1 : 0);
        int start = line.Start.Value;
        start += options.Trim ? TrimmedPrefixLength(bytes[start..end]) : 0;
        if (Exceeds(end - start))
        {
            int index = 0;
            WriteExceeded(bytes, start, end, [match], ref index, printed);
            return false;
        }

        int matchStart = Math.Clamp(match.Start, start, end);
        int matchEnd = Math.Clamp(match.End, matchStart, end);
        output.Write(bytes[start..matchStart]);
        if (matchEnd > matchStart)
        {
            output.WriteColoured(options.SpecsInUse.Match, bytes[matchStart..matchEnd]);
        }

        output.Write(bytes[matchEnd..end]);
        output.Write(options.LineTerminator);
        return true;
    }

    private void WriteColouredMatches(ReadOnlySpan<byte> bytes, int start, int end, IReadOnlyList<MatchSpan> matches, ref int index, bool isContext)
    {
        if (end > start && bytes[end - 1] == options.LineTerminator)
        {
            end--;
        }

        if (matches.Count == 0)
        {
            output.Write(bytes[start..end]);
            return;
        }

        bool highlight = HighlightOn(isContext);
        SetHighlightWhen(highlight);
        while (start < end)
        {
            index = NextMatchEndingAfter(matches, index, start);
            start = WritePiece(bytes, start, end, matches[index], highlight);
        }

        EndColourMatch(highlight);
        ResetWhen(highlight);
    }

    private static int NextMatchEndingAfter(IReadOnlyList<MatchSpan> matches, int index, int start)
    {
        while (matches[index].End <= start && index + 1 < matches.Count)
        {
            index++;
        }

        return index;
    }

    private int WritePiece(ReadOnlySpan<byte> bytes, int start, int end, MatchSpan match, bool highlight)
    {
        int upto;
        if (match.End <= start)
        {
            upto = end;
            EndColourMatch(highlight);
        }
        else if (start < match.Start)
        {
            upto = Math.Min(end, match.Start);
            EndColourMatch(highlight);
        }
        else
        {
            upto = Math.Min(end, match.End);
            StartColourMatch();
        }

        output.Write(bytes[start..upto]);
        return upto;
    }

    private bool HighlightOn(bool isContext) => options.Colours is { Highlight.IsNone: false } && !isContext;

    private void SetHighlightWhen(bool highlight)
    {
        if (highlight)
        {
            output.SetColour(options.SpecsInUse.Highlight);
        }
    }

    private void ResetWhen(bool highlight)
    {
        if (highlight)
        {
            output.ResetColour();
        }
    }

    private void StartColourMatch()
    {
        if (!inColourMatch)
        {
            output.SetColour(options.SpecsInUse.Match);
            inColourMatch = true;
        }
    }

    private void EndColourMatch(bool highlight)
    {
        if (inColourMatch)
        {
            SetHighlightWhen(highlight);
            ResetWhen(!highlight);
            inColourMatch = false;
        }
    }

    private void WriteExceeded(ReadOnlySpan<byte> bytes, int start, int end, IReadOnlyList<MatchSpan> matches, ref int index, PrintedLine printed)
    {
        if (options.MaxColumnsPreview)
        {
            WritePreview(bytes, start, end, matches, ref index, printed.IsContext);
        }
        else
        {
            output.Write(OmittedText(printed));
        }

        output.Write(options.LineTerminator);
    }

    private string OmittedText(PrintedLine printed) =>
        printed.OriginalMatchCount == 0 || options.OnlyMatching
            ? $"[Omitted long {(printed.IsContext ? "context" : "matching")} line]"
            : string.Create(CultureInfo.InvariantCulture, $"[Omitted long line with {printed.OriginalMatchCount} matches]");

    private void WritePreview(ReadOnlySpan<byte> bytes, int start, int end, IReadOnlyList<MatchSpan> matches, ref int index, bool isContext)
    {
        int previewEnd = start + PreviewLength(bytes[start..end], options.MaxColumns!.Value);
        WriteColouredMatches(bytes, start, previewEnd, matches, ref index, isContext);
        if (matches.Count == 0)
        {
            output.Write(" [... omitted end of long line]");
            return;
        }

        int remaining = matches.Count(match => match.Start >= previewEnd && match.Start < end);
        output.Write(string.Create(CultureInfo.InvariantCulture, $" [... {remaining} more {(remaining == 1 ? "match" : "matches")}]"));
    }

    private bool Exceeds(int length) => length > options.MaxColumns;

    private int PreviewLength(ReadOnlySpan<byte> content, long characters)
    {
        int length = 0;
        for (long taken = 0; taken < characters && length < content.Length && content[length] != options.LineTerminator; taken++)
        {
            Rune.DecodeFromUtf8(content[length..], out _, out int consumed);
            length += consumed;
        }

        return length;
    }

    internal int TrimmedPrefixLength(ReadOnlySpan<byte> content)
    {
        int start = 0;
        while (start < content.Length && content[start] != options.LineTerminator && IsAsciiSpace(content[start]))
        {
            start++;
        }

        return start;
    }

    private static bool IsAsciiSpace(byte value) => value is (byte)' ' or >= (byte)'\t' and <= (byte)'\r';
}
