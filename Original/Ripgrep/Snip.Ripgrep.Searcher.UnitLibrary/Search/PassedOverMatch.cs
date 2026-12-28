using Snip.Ripgrep.Matcher;

namespace Snip.Ripgrep.Searcher.Search;

/// <summary>
/// The matching line ripgrep passes over under <c>-v</c> with <c>--stop-on-nonmatch</c>. While it looks through whole buffers it finds that
/// line, reports the lines before it, and only then turns to testing line by line, from the line after it. It reports neither the matching
/// line nor, past <c>-m</c>'s limit, the lines before it. When the buffer ends without one, those lines are reported after all.
/// </summary>
/// <param name="matcher">Selects lines.</param>
/// <param name="options">The search options.</param>
internal sealed class PassedOverMatch(RipgrepMatcher matcher, SearcherOptions options)
{
    private readonly List<SearchEvent> held = [];
    private bool isOver = !(matcher.InvertsMatch && !matcher.TestsLinesOneByOne && options.StopOnNonmatch && !options.Passthru);

    /// <summary>Whether a matching line that follows in this buffer is still to be passed over.</summary>
    internal bool IsAhead { get; private set; }

    /// <summary>Tells that a line without a match was reported.</summary>
    internal void Select() => IsAhead = !isOver;

    /// <summary>Keeps a line past <c>-m</c>'s limit until it is known whether a matching line follows in the buffer.</summary>
    /// <param name="line">A line without a match.</param>
    /// <param name="most">The most lines that may be reported after the limit.</param>
    internal void Hold(SearchEvent line, long most)
    {
        if (held.Count < most)
        {
            held.Add(line);
        }
    }

    /// <summary>Passes over the matching line.</summary>
    internal void Pass()
    {
        held.Clear();
        IsAhead = false;
        isOver = true;
    }

    /// <summary>Ends a buffer. ripgrep tests line by line from the next one if a line was reported.</summary>
    /// <param name="hasReported">Whether a line without a match was reported.</param>
    /// <returns>The lines held, which no matching line followed.</returns>
    internal IReadOnlyList<SearchEvent> EndBuffer(bool hasReported)
    {
        SearchEvent[] released = [.. held];
        held.Clear();
        IsAhead = false;
        isOver |= hasReported;
        return released;
    }
}
