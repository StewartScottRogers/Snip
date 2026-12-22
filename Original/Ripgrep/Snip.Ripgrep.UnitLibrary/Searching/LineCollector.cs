using System.Text;
using Snip.Ripgrep.Matcher;
using Snip.Ripgrep.Printer.Standard;
using Snip.Ripgrep.Searcher.Search;
using PrintedMatch = Snip.Ripgrep.Printer.Standard.MatchSpan;

namespace Snip.Ripgrep.Searching;

/// <summary>Takes what the searcher finds in one file, one event at a time, and decides when enough is known.</summary>
/// <param name="matcher">Finds the matches in a line.</param>
/// <param name="output">What is printed.</param>
/// <param name="template">The <c>-r</c> value; null for none.</param>
/// <param name="invertsMatch">Whether lines that do not match are the ones searched for (<c>-v</c>).</param>
/// <param name="detection">What a NUL byte does in this file.</param>
internal sealed class LineCollector(
    RipgrepMatcher matcher, OutputSettings output, ReplacementTemplate? template, bool invertsMatch, BinaryDetection detection)
{
    private readonly List<SearchedLine> lines = [];

    /// <summary>The lines to print or count.</summary>
    public IReadOnlyList<SearchedLine> Lines => lines;

    /// <summary>The matching line that a NUL byte before it keeps from being printed; null when there is none.</summary>
    public SearchedLine? UnprintedMatch { get; private set; }

    /// <summary>The first NUL byte; null when none was found.</summary>
    public BinaryFinding? Binary { get; private set; }

    /// <summary>Whether each reported line is looked through for a NUL byte, as ripgrep does with a memory map.</summary>
    public bool LooksInReportedLines { get; set; }

    /// <summary>Where the last line reported ends.</summary>
    public long LastLineEnd { get; private set; }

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
            return false;
        }

        LastLineEnd = found.ByteOffset + found.Line.Length;
        bool isHidden = Binary is not null && output.PrintsLines && !output.IsJson;
        return found.Kind == SearchEventKind.Context ? AcceptContext(found, isHidden) : AcceptMatch(found, isHidden);
    }

    private bool AcceptContext(SearchEvent found, bool isHidden)
    {
        if (!isHidden && output.PrintsLines)
        {
            lines.Add(ToLine(found, isContext: true));
        }

        return !isHidden;
    }

    private bool AcceptMatch(SearchEvent found, bool isHidden)
    {
        SearchedLine line = ToLine(found, isContext: false);
        if (isHidden)
        {
            UnprintedMatch = line;
            return false;
        }

        lines.Add(line);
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
        bool findsMatches = output.NeedsMatches && isContext == invertsMatch;
        IReadOnlyList<PrintedMatch> matches = findsMatches ? FindMatches(bytes) : [];
        if (matches.Count == 0 && !output.PrintsLines)
        {
            // A counted line counts as one match at least.
            matches = [default];
        }

        return new SearchedLine(found.LineNumber, found.ByteOffset, bytes, matches, isContext);
    }

    private List<PrintedMatch> FindMatches(byte[] line)
    {
        // Only the last line of a file can lack its line feed.
        int length = line.AsSpan().TrimEnd((byte)'\n').Length;
        string text = Encoding.UTF8.GetString(line, 0, length);
        int[] offsets = ByteOffsets.Map(line.AsSpan(0, length), text.Length);
        return template is null
            ? [.. matcher.FindMatches(text).Select(match => ToPrinted(match, null))]
            : [.. matcher.FindCaptures(text).Select(match => ToPrinted(match.Span, template.Expand(name => ReadGroup(match, name))))];

        PrintedMatch ToPrinted(Matcher.MatchSpan match, byte[]? replacement) =>
            new(offsets[match.Index], offsets[match.Index + match.Length], replacement);

        byte[] ReadGroup(CapturedMatch match, string name) =>
            match.FindGroup(name) is Matcher.MatchSpan group ? line[offsets[group.Index]..offsets[group.Index + group.Length]] : [];
    }
}
