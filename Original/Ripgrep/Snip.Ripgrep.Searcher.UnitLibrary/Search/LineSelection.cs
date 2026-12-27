using Snip.Ripgrep.Matcher;

namespace Snip.Ripgrep.Searcher.Search;

/// <summary>
/// Decides, line by line, what ripgrep reports: matches, context lines and the breaks between them, under <c>-m</c>, <c>--passthru</c> and
/// <c>--stop-on-nonmatch</c>. It also follows ripgrep's position, which depends on whether ripgrep looks for matches through whole
/// buffers or tests one line at a time (ADR-0340).
/// </summary>
/// <param name="matcher">Selects lines.</param>
/// <param name="options">The search options.</param>
/// <param name="inverted">Follows the position under <c>-v</c>, while ripgrep looks through whole buffers.</param>
internal sealed class LineSelection(RipgrepMatcher matcher, SearcherOptions options, InvertedSearchPosition inverted)
{
    private readonly Queue<SearchEvent> before = new();
    private long lineNumber;
    private long matchCount;
    private long afterRemaining;
    private long lastReported;
    private bool sawMatch;
    private long position;
    private long keptFrom;
    private bool previousMatched;
    private readonly PassedOverMatch passedOver = new(matcher, options);
    private bool awaitsMatchPastLimit;
    private bool sawMatchPastLimit;

    /// <summary>Whether nothing more will be reported, so reading can stop.</summary>
    internal bool Finished { get; private set; }

    /// <summary>Whether the lines taken last were looked through only for a match after <c>-m</c>'s limit, which leaves ripgrep's position where it was.</summary>
    internal bool AwaitsMatch => awaitsMatchPastLimit;

    /// <summary>The offset from which ripgrep keeps the lines taken: those it may still report as context, and one more.</summary>
    internal long KeepFrom => ContextEnabled ? keptFrom : long.MaxValue;

    private bool LimitReached => matchCount >= (options.MaxCount ?? long.MaxValue);

    private bool ContextEnabled => options.BeforeContext > 0 || options.AfterContext > 0;

    // Past -m's limit nothing more is reported once the lines after it are, unless a matching line is still to be found.
    private bool IsExhausted => LimitReached && afterRemaining == 0 && !passedOver.IsAhead && !awaitsMatchPastLimit;

    private bool TestsOneByOne => matcher.TestsLinesOneByOne || options.Passthru || (options.StopOnNonmatch && sawMatch);

    private bool FollowsInverted => matcher.InvertsMatch && !TestsOneByOne;

    /// <summary>Takes the next line and returns what it reports. The search moves on as the events are asked for.</summary>
    /// <param name="read">The line.</param>
    /// <returns>The events, in order.</returns>
    internal IEnumerable<SearchEvent> Accept(ReadLine read)
    {
        bool testsOneByOne = TestsOneByOne;
        if (IsExhausted)
        {
            // Testing one line at a time, ripgrep stops only here, when it has the next line.
            Finished = true;
            return [];
        }

        if (testsOneByOne)
        {
            position = read.End;
        }

        lineNumber++;
        SearchEvent line = new(SearchEventKind.Context, lineNumber, read.ByteOffset, read.Bytes) { FollowsText = !read.StartsBuffer };
        bool selected = Selects(read, testsOneByOne);
        return awaitsMatchPastLimit ? AwaitMatch(read, line, selected) : Take(read, line, selected, testsOneByOne);
    }

    /// <summary>Tells that every line of a buffer was taken. A memory-mapped file is one buffer.</summary>
    /// <param name="end">The offset after the last of them.</param>
    /// <returns>What is reported only now that no line with a match followed.</returns>
    internal IEnumerable<SearchEvent> EndBuffer(long end)
    {
        if (awaitsMatchPastLimit)
        {
            // No match followed, so ripgrep is where it was when it reported the last line.
            Finished = true;
            return [];
        }

        position = end;
        inverted.EndBuffer();
        return passedOver.EndBuffer(sawMatch).SelectMany(held => Report(held with { Kind = SearchEventKind.Match }, mayBreak: true));
    }

    /// <summary>ripgrep's position when the search ends at the line taken last.</summary>
    internal long Locate() => FollowsInverted ? inverted.Locate() : position;

    private static long EndOf(SearchEvent line) => line.ByteOffset + line.Line.Length;

    private bool Selects(ReadLine read, bool testsOneByOne)
    {
        bool startsSearch = read.StartsBuffer || previousMatched;
        // Past -m's limit ripgrep tests each line of context by itself, but still searches the buffer for the next match.
        bool testsAlone = testsOneByOne || (LimitReached && !awaitsMatchPastLimit);
        bool selected = matcher.SelectsLine(LineText.Of(read, matcher, options.LineTerminator, testsAlone, startsSearch));
        previousMatched = selected != matcher.InvertsMatch;
        return selected;
    }

    private IEnumerable<SearchEvent> Take(ReadLine read, SearchEvent line, bool selected, bool testsOneByOne)
    {
        if (passedOver.IsAhead && (!selected || LimitReached))
        {
            position = read.End;
            return PassOver(line, selected);
        }

        if (LimitReached)
        {
            return AcceptAfterLimit(read, line, selected, testsOneByOne);
        }

        inverted.TakeLine(read);
        return selected ? AcceptMatch(line, testsOneByOne) : AcceptNonmatch(line);
    }

    // Under -v with --stop-on-nonmatch: the matching line, and what -m leaves of the lines before it, are not reported.
    private IEnumerable<SearchEvent> PassOver(SearchEvent line, bool selected)
    {
        if (selected)
        {
            passedOver.Hold(line, afterRemaining);
        }
        else
        {
            passedOver.Pass();
            Remember(line);
        }

        return [];
    }

    // Past -m's limit under -v, ripgrep reports the lines before the next match as context before it, and that line itself.
    private IEnumerable<SearchEvent> AwaitMatch(ReadLine read, SearchEvent line, bool selected)
    {
        Remember(line);
        if (selected)
        {
            return [];
        }

        Finished = true;
        return inverted.IsFollowedInBuffer(read) ? TakeContextBefore().SelectMany(context => Report(context, mayBreak: true)) : [];
    }

    private void FinishOrAwaitMatch()
    {
        awaitsMatchPastLimit = options.BeforeContext > 0 && FollowsInverted && !sawMatchPastLimit;
        Finished = !awaitsMatchPastLimit;
    }

    private IEnumerable<SearchEvent> AcceptAfterLimit(ReadLine read, SearchEvent line, bool selected, bool testsOneByOne)
    {
        inverted.TakeLineAfterLimit(read, selected);
        if (selected)
        {
            position = read.End;
        }

        // Testing one line at a time, ripgrep no longer looks for matches here.
        bool isMatch = selected && !testsOneByOne;
        sawMatchPastLimit |= !selected;
        foreach (SearchEvent found in Report(isMatch ? line with { Kind = SearchEventKind.Match } : line, mayBreak: isMatch))
        {
            yield return found;
        }

        CountAfterLimit(testsOneByOne);
    }

    private void CountAfterLimit(bool testsOneByOne)
    {
        afterRemaining--;
        Finished = options.StopOnNonmatch;
        if (!Finished && afterRemaining == 0 && !testsOneByOne)
        {
            FinishOrAwaitMatch();
        }
    }

    private IEnumerable<SearchEvent> AcceptMatch(SearchEvent line, bool testsOneByOne)
    {
        foreach (SearchEvent found in TakeContextBefore().SelectMany(context => Report(context, mayBreak: true)))
        {
            yield return found;
        }

        position = EndOf(line);
        foreach (SearchEvent found in Report(line with { Kind = SearchEventKind.Match }, mayBreak: true))
        {
            yield return found;
        }

        CountMatch(testsOneByOne);
    }

    private IEnumerable<SearchEvent> TakeContextBefore()
    {
        while (before.TryDequeue(out SearchEvent? context))
        {
            yield return context;
        }
    }

    private void CountMatch(bool testsOneByOne)
    {
        matchCount++;
        sawMatch = true;
        afterRemaining = options.Passthru ? long.MaxValue : options.AfterContext;
        passedOver.Select();
        if (LimitReached)
        {
            inverted.ReachLimit();
            if (afterRemaining == 0 && !testsOneByOne && !passedOver.IsAhead)
            {
                FinishOrAwaitMatch();
            }
        }
    }

    private IEnumerable<SearchEvent> AcceptNonmatch(SearchEvent line)
    {
        if (options.Passthru || afterRemaining > 0)
        {
            foreach (SearchEvent found in Report(line, mayBreak: false))
            {
                yield return found;
            }

            afterRemaining--;
        }
        else
        {
            Remember(line);
        }

        Finished = options.StopOnNonmatch && sawMatch;
    }

    private void Remember(SearchEvent line)
    {
        before.Enqueue(line);
        if (before.Count > options.BeforeContext)
        {
            keptFrom = before.Dequeue().ByteOffset;
        }
    }

    // ripgrep puts no break before a line of context after a match, also where it passed over the line between them.
    private IEnumerable<SearchEvent> Report(SearchEvent line, bool mayBreak)
    {
        bool followsGap = ContextEnabled && lastReported > 0 && line.LineNumber > lastReported + 1;
        if (followsGap && mayBreak)
        {
            yield return SearchEvent.ContextBreak;
        }

        yield return followsGap && !mayBreak ? line with { FollowsGapWithoutBreak = true } : line;
        lastReported = line.LineNumber;
        keptFrom = EndOf(line);
    }
}
