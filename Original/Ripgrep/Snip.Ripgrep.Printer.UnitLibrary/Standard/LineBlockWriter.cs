namespace Snip.Ripgrep.Printer.Standard;

/// <summary>
/// Writes the lines of matches that may cross lines (<c>-U</c>), which the searcher hands over together, as rg 16.0.0 does: each
/// line has its own number and byte offset, while the column counts from the start of the first.
/// </summary>
/// <param name="prelude">Writes the fields before each line.</param>
/// <param name="content">Writes each line.</param>
/// <param name="options">The printer options.</param>
internal sealed class LineBlockWriter(PreludeWriter prelude, LineContentWriter content, StandardPrinterOptions options)
{
    /// <summary>Writes the lines.</summary>
    /// <param name="path">The file's path.</param>
    /// <param name="block">The lines as they were searched.</param>
    /// <param name="bytes">The lines to print, after <c>-r</c>.</param>
    /// <param name="printed">What is known of the lines.</param>
    public void Write(PrintedPath path, SearchedLine block, byte[] bytes, PrintedLine printed)
    {
        if (printed.RecordedMatches.Count == 0)
        {
            WriteWithoutMatches(path, block, bytes, printed);
        }
        else if (options.OnlyMatching)
        {
            WriteOnlyMatching(path, block, bytes, printed);
        }
        else if (options.Vimgrep)
        {
            WriteFirstLineOfEachMatch(path, block, bytes, printed);
        }
        else
        {
            WriteWithMatches(path, block, bytes, printed);
        }
    }

    private void WriteWithoutMatches(PrintedPath path, SearchedLine block, byte[] bytes, PrintedLine printed)
    {
        SearchedLine numbered = block;
        for (int start = 0; start < bytes.Length; numbered = NextNumber(numbered))
        {
            int end = LineEnd(bytes, start);
            prelude.Write(path, numbered, null, block.AbsoluteOffset + start);
            content.WriteLine(bytes.AsSpan(start, end - start), printed);
            start = end;
        }
    }

    private void WriteWithMatches(PrintedPath path, SearchedLine block, byte[] bytes, PrintedLine printed)
    {
        SearchedLine numbered = block;
        int index = 0;
        for (int start = 0; start < bytes.Length; numbered = NextNumber(numbered))
        {
            int end = LineEnd(bytes, start);
            prelude.Write(path, numbered, printed.RecordedMatches[0].Start + 1, block.AbsoluteOffset + start);
            content.WriteLineOfBlock(bytes, start..end, printed.RecordedMatches, ref index, printed);
            start = end;
        }
    }

    /// <summary>Writes the part of each match in each line. Leading white space that <c>--trim</c> removes is no part of any.</summary>
    private void WriteOnlyMatching(PrintedPath path, SearchedLine block, byte[] bytes, PrintedLine printed)
    {
        IReadOnlyList<MatchSpan> matches = printed.RecordedMatches;
        SearchedLine numbered = block;
        int index = 0;
        for (int start = 0; start < bytes.Length; numbered = NextNumber(numbered))
        {
            int next = LineEnd(bytes, start);
            int end = next - options.LineEndingLength(bytes.AsSpan(start, next - start));
            start += options.Trim ? content.TrimmedPrefixLength(bytes.AsSpan(start, end - start)) : 0;
            while (NextPart(matches, ref index, start, end) is Range part)
            {
                MatchSpan match = matches[index];
                prelude.Write(path, numbered, match.Start + 1, block.AbsoluteOffset + match.Start);
                content.WritePartOfMatch(bytes, part, matches, ref index, printed);
                start = part.End.Value;
            }

            start = next;
        }
    }

    /// <summary>The next part of a match between two positions of one line, with <paramref name="index"/> moved to that match; null when there is none.</summary>
    private static Range? NextPart(IReadOnlyList<MatchSpan> matches, ref int index, int start, int end)
    {
        while (start < end)
        {
            while (index + 1 < matches.Count && matches[index].End <= start)
            {
                index++;
            }

            MatchSpan match = matches[index];
            if (match.End <= start)
            {
                break;
            }

            if (match.Start <= start)
            {
                return start..Math.Min(end, match.End);
            }

            start = match.Start;
        }

        return null;
    }

    private void WriteFirstLineOfEachMatch(PrintedPath path, SearchedLine block, byte[] bytes, PrintedLine printed)
    {
        SearchedLine numbered = block;
        int start = 0;
        int end = LineEnd(bytes, 0);
        foreach (MatchSpan match in printed.RecordedMatches)
        {
            while (end <= match.Start && end < bytes.Length)
            {
                start = end;
                end = LineEnd(bytes, start);
                numbered = NextNumber(numbered);
            }

            WriteUntilWhole(path, numbered, block, bytes, start, match, printed);
        }
    }

    /// <summary>Writes the first line of a match, and as rg does the next one too for as long as <c>-M</c> shortens them.</summary>
    private void WriteUntilWhole(PrintedPath path, SearchedLine numbered, SearchedLine block, byte[] bytes, int start, MatchSpan match, PrintedLine printed)
    {
        bool isWhole = false;

        // An empty match at the start of a line lies in none, and one after the last line's end is not printed.
        while (!isWhole && start < match.End && match.Start < bytes.Length)
        {
            int end = LineEnd(bytes, start);
            prelude.Write(path, numbered, Math.Max(0, match.Start - start) + 1, block.AbsoluteOffset + start);
            isWhole = content.WriteLineOfMatch(bytes, start..end, match, printed);
            numbered = NextNumber(numbered);
            start = end;
        }
    }

    private static SearchedLine NextNumber(SearchedLine line) => line with { LineNumber = line.LineNumber + 1 };

    private int LineEnd(byte[] bytes, int start)
    {
        int found = Array.IndexOf(bytes, options.LineTerminator, start);
        return found < 0 ? bytes.Length : found + 1;
    }
}
