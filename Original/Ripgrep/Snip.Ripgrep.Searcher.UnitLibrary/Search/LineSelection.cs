using Snip.Ripgrep.Matcher;

namespace Snip.Ripgrep.Searcher.Search;

/// <summary>
/// Decides, line by line, what ripgrep reports: matches, context lines and the breaks between them, under <c>-m</c>, <c>--passthru</c> and
/// <c>--stop-on-nonmatch</c>. It also follows ripgrep's position, which depends on whether ripgrep looks for matches through whole
/// buffers or tests one line at a time (ADR-0340).
/// </summary>
/// <param name="matcher">Selects lines.</param>
/// <param name="options">The search options.</param>
/// <param name="terminator">The byte that ends a line, left out of the text the matcher sees.</param>
/// <param name="inverted">Follows the position under <c>-v</c>, while ripgrep looks through whole buffers.</param>
internal sealed class LineSelection(RipgrepMatcher matcher, SearcherOptions options, byte terminator, InvertedSearchPosition inverted)
{
    private readonly Queue<SearchEvent> before = new();
    private long lineNumber;
    private long matchCount;
    private long afterRemaining;
    private long lastReported;
    private bool sawMatch;
    private long position;
    private long keptFrom;

    /// <summary>Whether nothing more will be reported, so reading can stop.</summary>
    internal bool Finished { get; private set; }

    /// <summary>The offset from which ripgrep keeps the lines taken: those it may still report as context, and one more.</summary>
    internal long KeepFrom => ContextEnabled ? keptFrom : long.MaxValue;

    private bool LimitReached => matchCount >= (options.MaxCount ?? long.MaxValue);

    private bool ContextEnabled => options.BeforeContext > 0 || options.AfterContext > 0;

    private bool TestsOneByOne => matcher.TestsLinesOneByOne || options.Passthru || (options.StopOnNonmatch && sawMatch);

    private bool FollowsInverted => matcher.InvertsMatch && !TestsOneByOne;

    /// <summary>Takes the next line and returns what it reports. The search moves on as the events are asked for.</summary>
    /// <param name="read">The line.</param>
    /// <returns>The events, in order.</returns>
    internal IEnumerable<SearchEvent> Accept(ReadLine read)
    {
        bool testsOneByOne = TestsOneByOne;
        if (LimitReached && afterRemaining == 0)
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
        SearchEvent line = new(SearchEventKind.Context, lineNumber, read.ByteOffset, read.Bytes);
        bool selected = matcher.SelectsLine(LineText.Of(read, terminator));
        if (LimitReached)
        {
            return AcceptAfterLimit(read, line, selected, testsOneByOne);
        }

        inverted.TakeLine(read);
        return selected ? AcceptMatch(line, testsOneByOne) : AcceptNonmatch(line);
    }

    /// <summary>Tells that every line of a buffer was taken. A memory-mapped file is one buffer.</summary>
    /// <param name="end">The offset after the last of them.</param>
    internal void EndBuffer(long end)
    {
        position = end;
        inverted.EndBuffer();
    }

    /// <summary>ripgrep's position when the search ends at the line taken last.</summary>
    internal long Locate() => FollowsInverted ? inverted.Locate() : position;

    private static long EndOf(SearchEvent line) => line.ByteOffset + line.Line.Length;

    private IEnumerable<SearchEvent> AcceptAfterLimit(ReadLine read, SearchEvent line, bool selected, bool testsOneByOne)
    {
        inverted.TakeLineAfterLimit(read, selected);
        if (selected)
        {
            position = read.End;
        }

        // Testing one line at a time, ripgrep no longer looks for matches here.
        bool isMatch = selected && !testsOneByOne;
        foreach (SearchEvent found in Report(isMatch ? line with { Kind = SearchEventKind.Match } : line))
        {
            yield return found;
        }

        CountAfterLimit(testsOneByOne);
    }

    private void CountAfterLimit(bool testsOneByOne)
    {
        afterRemaining--;
        Finished = options.StopOnNonmatch || (afterRemaining == 0 && !testsOneByOne);
    }

    private IEnumerable<SearchEvent> AcceptMatch(SearchEvent line, bool testsOneByOne)
    {
        foreach (SearchEvent found in TakeContextBefore().SelectMany(Report))
        {
            yield return found;
        }

        position = EndOf(line);
        foreach (SearchEvent found in Report(line with { Kind = SearchEventKind.Match }))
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
        if (LimitReached)
        {
            inverted.ReachLimit();
            Finished = afterRemaining == 0 && !testsOneByOne;
        }
    }

    private IEnumerable<SearchEvent> AcceptNonmatch(SearchEvent line)
    {
        if (options.Passthru || afterRemaining > 0)
        {
            foreach (SearchEvent found in Report(line))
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

    private IEnumerable<SearchEvent> Report(SearchEvent line)
    {
        if (ContextEnabled && lastReported > 0 && line.LineNumber > lastReported + 1)
        {
            yield return SearchEvent.ContextBreak;
        }

        yield return line;
        lastReported = line.LineNumber;
        keptFrom = EndOf(line);
    }
}
