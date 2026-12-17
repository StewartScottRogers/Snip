using System.Text;
using Snip.Ripgrep.Matcher;

namespace Snip.Ripgrep.Searcher.Search;

/// <summary>Decides, line by line, what ripgrep reports: matches, context lines and the breaks between them, under <c>-m</c>, <c>--passthru</c> and <c>--stop-on-nonmatch</c>.</summary>
/// <param name="matcher">Selects lines.</param>
/// <param name="options">The search options.</param>
/// <param name="terminator">The byte that ends a line, left out of the text the matcher sees.</param>
internal sealed class LineSelection(RipgrepMatcher matcher, SearcherOptions options, byte terminator)
{
    private readonly Queue<SearchEvent> before = new();
    private long lineNumber;
    private long matchCount;
    private long afterRemaining;
    private long lastReported;
    private bool sawMatch;

    /// <summary>Whether nothing more will be reported, so reading can stop.</summary>
    internal bool Finished { get; private set; }

    private bool LimitReached => matchCount >= (options.MaxCount ?? long.MaxValue);

    private bool ContextEnabled => options.BeforeContext > 0 || options.AfterContext > 0;

    /// <summary>Takes the next thing read and returns what it reports.</summary>
    /// <param name="read">A line, or the first NUL byte.</param>
    /// <returns>The events, in order.</returns>
    internal List<SearchEvent> Accept(ReadLine read)
    {
        List<SearchEvent> events = [];
        if (read.Line is null)
        {
            events.Add(SearchEvent.BinaryData(read.ByteOffset));
            return events;
        }

        lineNumber++;
        SearchEvent line = new(SearchEventKind.Context, lineNumber, read.ByteOffset, read.Line);
        bool selected = matcher.SelectsLine(TextOf(read.Line));
        if (LimitReached)
        {
            AcceptAfterLimit(line, selected, events);
        }
        else if (selected)
        {
            AcceptMatch(line, events);
        }
        else
        {
            AcceptNonmatch(line, events);
        }

        return events;
    }

    private void AcceptAfterLimit(SearchEvent line, bool selected, List<SearchEvent> events)
    {
        Report(selected && !options.Passthru ? line with { Kind = SearchEventKind.Match } : line, events);
        afterRemaining--;
        Finished = afterRemaining == 0;
    }

    private void AcceptMatch(SearchEvent line, List<SearchEvent> events)
    {
        while (before.TryDequeue(out SearchEvent? context))
        {
            Report(context, events);
        }

        Report(line with { Kind = SearchEventKind.Match }, events);
        matchCount++;
        sawMatch = true;
        afterRemaining = options.Passthru ? long.MaxValue : options.AfterContext;
        Finished = LimitReached && afterRemaining == 0;
    }

    private void AcceptNonmatch(SearchEvent line, List<SearchEvent> events)
    {
        if (options.Passthru || afterRemaining > 0)
        {
            Report(line, events);
            afterRemaining--;
        }
        else if (options.BeforeContext > 0)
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
            before.Dequeue();
        }
    }

    private void Report(SearchEvent line, List<SearchEvent> events)
    {
        if (ContextEnabled && lastReported > 0 && line.LineNumber > lastReported + 1)
        {
            events.Add(SearchEvent.ContextBreak);
        }

        events.Add(line);
        lastReported = line.LineNumber;
    }

    private string TextOf(byte[] line)
    {
        int length = line[^1] == terminator ? line.Length - 1 : line.Length;
        return Encoding.UTF8.GetString(line, 0, length);
    }
}
