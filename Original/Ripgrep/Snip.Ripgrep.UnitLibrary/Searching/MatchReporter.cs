using Snip.Ripgrep.Matcher;
using Snip.Ripgrep.Printer.Standard;
using Snip.Ripgrep.Searcher.Search;
using PrintedMatch = Snip.Ripgrep.Printer.Standard.MatchSpan;

namespace Snip.Ripgrep.Searching;

/// <summary>Takes what the searcher finds in one file, one event at a time, has it printed or counted, and decides when enough is known.</summary>
/// <param name="matcher">Finds the matches in a line.</param>
/// <param name="output">What is printed.</param>
/// <param name="file">Prints and counts the lines of the file.</param>
/// <param name="template">The <c>-r</c> value; null for none.</param>
/// <param name="invertsMatch">Whether lines that do not match are the ones searched for (<c>-v</c>).</param>
/// <param name="detection">What a NUL byte does in this file.</param>
internal sealed class MatchReporter(
    RipgrepMatcher matcher, OutputSettings output, FilePrinter file, ReplacementTemplate? template, bool invertsMatch, BinaryDetection detection)
{
    private readonly PrintedMatchFinder finder = new(matcher, template, output.Printer);
    private bool followsContextBreak;

    /// <summary>The first NUL byte; null when none was found.</summary>
    public BinaryFinding? Binary { get; private set; }

    /// <summary>Whether each reported line is looked through for a NUL byte, as ripgrep does with a memory map and with a file searched as one text.</summary>
    public bool LooksInReportedLines { get; set; }

    /// <summary>Takes one event, and tells whether the search goes on.</summary>
    /// <param name="found">The event.</param>
    public bool Accept(SearchEvent found)
    {
        switch (found.Kind)
        {
            case SearchEventKind.BinaryData:
                Binary = new BinaryFinding(found.ByteOffset, detection == BinaryDetection.Quit);
                return true;
            case SearchEventKind.ContextBreak:
                followsContextBreak = true;
                return true;
            default:
                return AcceptLine(found);
        }
    }

    private bool AcceptLine(SearchEvent found)
    {
        LookForBinary(found);
        if (Binary is { StoppedSearch: true })
        {
            // rg prints the separator before it looks through a context line, and after it looks through a matching one.
            EndContextBreak(isHidden: found.Kind == SearchEventKind.Context && output.PrintsBinaryMessage);
            return false;
        }

        bool isHidden = Binary is not null && output.PrintsBinaryMessage;
        EndContextBreak(isHidden);
        return found.Kind == SearchEventKind.Context ? AcceptContext(found, isHidden) : AcceptMatch(found, isHidden);
    }

    // The printer separates the lines it prints. A hidden line is replaced by a message, before which rg prints the separator too.
    private void EndContextBreak(bool isHidden)
    {
        if (isHidden && followsContextBreak)
        {
            file.PrintContextBreak();
        }

        followsContextBreak = false;
    }

    private bool AcceptContext(SearchEvent found, bool isHidden)
    {
        if (!isHidden && output.PrintsLines)
        {
            file.Print(ToLine(found, isContext: true));
        }

        return !isHidden;
    }

    private bool AcceptMatch(SearchEvent found, bool isHidden)
    {
        SearchedLine line = ToLine(found, isContext: false);
        if (isHidden)
        {
            // The binary file message is printed in its place.
            file.Count(line);
            return false;
        }

        file.Print(line);
        return !output.StopsAtFirstMatch;
    }

    private void LookForBinary(SearchEvent found)
    {
        int nul = LooksInReportedLines && Binary is null ? found.Line.Span.IndexOf((byte)0) : -1;
        if (nul >= 0)
        {
            Binary = new BinaryFinding(found.ByteOffset + nul, detection == BinaryDetection.Quit);
        }
    }

    private SearchedLine ToLine(SearchEvent found, bool isContext)
    {
        byte[] bytes = found.Line.ToArray();

        // Under -v it is the context lines that match.
        IReadOnlyList<PrintedMatch> matches = FindsMatches(found, isContext) ? FindMatches(found, bytes) : [];
        if (matches.Count == 0 && !output.PrintsLines)
        {
            // A counted line counts as one match at least.
            matches = [default];
        }

        return new SearchedLine(found.LineNumber, found.ByteOffset, bytes, matches, isContext) { LineCount = CountLines(bytes), FollowsGapWithoutBreak = found.FollowsGapWithoutBreak };
    }

    // Under -v it is the context lines that match. A matched line can hold matches too: past -m's limit, and where a record by
    // itself matches what it does not beside its NULs.
    private bool FindsMatches(SearchEvent found, bool isContext) =>
        (output.NeedsMatches || output.CountsMatches)
        && (isContext == invertsMatch || (!isContext && (found.MayHoldMatches || matcher.SeesAroundRecords)));

    private IReadOnlyList<PrintedMatch> FindMatches(SearchEvent found, byte[] bytes)
    {
        if (!matcher.SearchesAcrossLines)
        {
            // ripgrep's printer is given a line of context alone, without the buffer it is in.
            return finder.FindInLine(bytes, found.FollowsText && found.Kind != SearchEventKind.Context);
        }

        // ripgrep looks at a context line by itself, but with its terminator.
        int start = (int)found.ByteOffset;
        if (found.Kind == SearchEventKind.Context)
        {
            return finder.FindInText(bytes, ..bytes.Length);
        }

        Range lines = start..(start + bytes.Length);
        return found.MayHoldMatches ? finder.FindNearLine(found.WholeText, lines) : finder.FindInText(found.WholeText, lines);
    }

    private int CountLines(byte[] bytes)
    {
        if (!matcher.SearchesAcrossLines)
        {
            return 1;
        }

        byte terminator = output.Printer.LineTerminator;
        return bytes.AsSpan().Count(terminator) + (bytes[^1] == terminator ? 0 : 1);
    }
}
