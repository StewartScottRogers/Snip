using Snip.Ripgrep.Matcher;

namespace Snip.Ripgrep.Searcher.Search;

/// <summary>
/// Searches one file as one text, as ripgrep does under <c>-U</c> when a match may cross lines. Matches whose lines overlap or
/// touch are reported together, as one event that holds all of their lines.
/// </summary>
/// <param name="matcher">Finds the matches.</param>
/// <param name="options">The search options. <c>--stop-on-nonmatch</c> has no effect here, as in ripgrep.</param>
/// <param name="text">What is searched.</param>
internal sealed class WholeTextSearch(RipgrepMatcher matcher, SearcherOptions options, WholeText text)
{
    private int position;
    private TextSpan? upcoming;
    private long matchCount;
    private long afterRemaining;
    private int reportedTo;
    private bool hasReported;
    private long lineNumber = 1;
    private int countedTo;

    private bool LimitReached => matchCount >= (options.MaxCount ?? long.MaxValue);

    private bool ContextEnabled => options.BeforeContext > 0 || options.AfterContext > 0;

    /// <summary>ripgrep's position in the bytes searched: past the last match it looked for, which it finds before it reports the one before.</summary>
    public long Locate() => text.ByteOffset(Math.Min(position, text.Length));

    /// <summary>Searches the text.</summary>
    /// <returns>What is found, in order.</returns>
    public IEnumerable<SearchEvent> Search()
    {
        SearchEvent? binary = FindBinary();
        IEnumerable<SearchEvent> before = binary is null ? [] : [binary];
        if (binary is not null && options.BinaryDetection == BinaryDetection.Quit)
        {
            return before;
        }

        return before.Concat(matcher.InvertsMatch ? SearchInverted() : SearchMatches()).Concat(LastContext());
    }

    /// <summary>Looks for a NUL as far as ripgrep does before it starts.</summary>
    private SearchEvent? FindBinary()
    {
        if (options.BinaryDetection == BinaryDetection.None)
        {
            return null;
        }

        int nul = text.Bytes.Span[..Math.Min(text.Bytes.Length, SearcherOptions.DefaultBufferCapacity)].IndexOf((byte)0);
        return nul < 0 ? null : SearchEvent.BinaryData(nul);
    }

    private IEnumerable<SearchEvent> SearchMatches()
    {
        while (NextMatchedLines() is TextSpan matched)
        {
            foreach (SearchEvent found in ReportMatch(matched))
            {
                yield return found;
            }
        }
    }

    /// <summary>The lines of the next matches whose lines overlap or touch; null when there are none.</summary>
    private TextSpan? NextMatchedLines()
    {
        TextSpan? block = upcoming;
        upcoming = null;
        while (upcoming is null && FindNext() is MatchSpan match)
        {
            int end = match.Index + match.Length;
            position = match.Length == 0 ? end + 1 : end;
            block = block is TextSpan held ? Extend(held, match, end) : text.LinesOf(match.Index, end);
        }

        return block;
    }

    /// <summary>Adds a match's lines to those held, or keeps them for next time when there is a line between.</summary>
    private TextSpan Extend(TextSpan held, MatchSpan match, int matchEnd)
    {
        if (HoldsMatch(held, match.Length, matchEnd))
        {
            return held;
        }

        TextSpan lines = text.LinesOf(match.Index, matchEnd);
        if (held.End < lines.Start)
        {
            upcoming = lines;
            return held;
        }

        return held with { End = lines.End };
    }

    /// <summary>Whether a match ends in lines already held, so that a long line with many matches is not measured for each of them.</summary>
    private static bool HoldsMatch(TextSpan held, int matchLength, int matchEnd) =>
        matchEnd < held.End || (matchEnd == held.End && matchLength > 0);

    private IEnumerable<SearchEvent> SearchInverted()
    {
        while (position < text.Length)
        {
            TextSpan unmatched = NextUnmatched();
            if (unmatched.IsEmpty)
            {
                continue;
            }

            foreach (SearchEvent context in ContextBefore(unmatched.Start))
            {
                yield return context;
            }

            foreach (TextSpan line in text.SplitLines(unmatched))
            {
                foreach (SearchEvent found in Report(SearchEventKind.Match, line))
                {
                    yield return found;
                }
            }
        }
    }

    /// <summary>The lines before the next match, which is passed over; empty when the match starts at once.</summary>
    private TextSpan NextUnmatched()
    {
        int start = position;
        if (FindNext() is not MatchSpan match)
        {
            return new TextSpan(start, text.Length);
        }

        TextSpan lines = text.LinesOf(match.Index, match.Index + match.Length);
        position = lines.End;
        return new TextSpan(start, lines.Start);
    }

    /// <summary>The next match, which ripgrep looks for as if the text began where the last one ended. Without one the search is at its end.</summary>
    private MatchSpan? FindNext()
    {
        if (position < text.Length && !LimitReached && matcher.FindFirstInRest(text.Searched, position) is MatchSpan match)
        {
            matchCount++;
            return match;
        }

        position = text.Length;
        return null;
    }

    private IEnumerable<SearchEvent> ReportMatch(TextSpan matched)
    {
        foreach (SearchEvent context in ContextBefore(matched.Start))
        {
            yield return context;
        }

        // Only a match after the last line's terminator has no line, and ripgrep never reports it.
        if (!matched.IsEmpty)
        {
            foreach (SearchEvent found in Report(SearchEventKind.Match, matched))
            {
                yield return found;
            }
        }
    }

    private IEnumerable<SearchEvent> ContextBefore(int start) =>
        options.Passthru ? OtherContext(start) : AfterContext(start).Concat(BeforeContext(start));

    /// <summary>The context after the last match. A deferred sequence, so it starts when everything before is reported.</summary>
    private IEnumerable<SearchEvent> LastContext()
    {
        foreach (SearchEvent context in options.Passthru ? OtherContext(text.Length) : AfterContext(text.Length))
        {
            yield return context;
        }
    }

    private IEnumerable<SearchEvent> OtherContext(int end) =>
        text.SplitLines(new TextSpan(reportedTo, end)).SelectMany(line => Report(SearchEventKind.Context, line));

    private IEnumerable<SearchEvent> AfterContext(int end) =>
        text.SplitLines(new TextSpan(reportedTo, end)).TakeWhile(_ => afterRemaining > 0).SelectMany(ReportAfter);

    private IEnumerable<SearchEvent> ReportAfter(TextSpan line)
    {
        // Past -m, ripgrep still tells the lines that match from the others.
        bool isMatch = LimitReached && matcher.SelectsLine(text.TextOf(line));
        long remaining = afterRemaining - 1;
        foreach (SearchEvent found in Report(isMatch ? SearchEventKind.Match : SearchEventKind.Context, line))
        {
            yield return found;
        }

        afterRemaining = remaining;
    }

    // A deferred sequence, so it starts after the lines AfterContext reports.
    private IEnumerable<SearchEvent> BeforeContext(int end)
    {
        if (options.BeforeContext == 0)
        {
            yield break;
        }

        int start = text.StartOfLastLines(new TextSpan(reportedTo, end), options.BeforeContext);
        foreach (TextSpan line in text.SplitLines(new TextSpan(start, end)))
        {
            foreach (SearchEvent found in Report(SearchEventKind.Context, line))
            {
                yield return found;
            }
        }
    }

    // Past -m's limit ripgrep looks for no more matches under -v, and reports lines with one among those without.
    private bool MayHoldMatches(SearchEventKind kind) => matcher.InvertsMatch && kind == SearchEventKind.Match && LimitReached;

    private IEnumerable<SearchEvent> Report(SearchEventKind kind, TextSpan lines)
    {
        if (ContextEnabled && hasReported && reportedTo < lines.Start)
        {
            yield return SearchEvent.ContextBreak;
        }

        lineNumber += text.CountLineEnds(countedTo, lines.Start);
        countedTo = lines.Start;
        reportedTo = lines.End;
        hasReported = true;
        if (kind == SearchEventKind.Match)
        {
            afterRemaining = options.AfterContext;
        }

        int start = text.ByteOffset(lines.Start);
        int end = text.ByteOffset(lines.End);
        yield return new SearchEvent(kind, lineNumber, start, text.Bytes[start..end]) { WholeText = text.Bytes, MayHoldMatches = MayHoldMatches(kind) };
    }
}
