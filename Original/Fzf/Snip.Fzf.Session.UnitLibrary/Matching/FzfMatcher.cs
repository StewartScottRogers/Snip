using System.Threading.Channels;
using Snip.Fzf.Query;
using Snip.Fzf.Session.Items;

namespace Snip.Fzf.Session.Matching;

/// <summary>
/// The live finder's matcher, translated from fzf 0.76.0's <c>Matcher</c> (<c>src/matcher.go</c>): searches the latest
/// request off the caller's thread, a chunk at a time, drops a search a newer request cancels, and tells the finder's
/// loop through <see cref="Events"/> when a result list is ready and when it has nothing left to do.
/// </summary>
/// <remarks>
/// Only one search runs at a time and only the latest request waits: a request that arrives while another waits
/// replaces it, as fzf's request box keeps one value. Searches run on the given <see cref="TaskScheduler"/> and give it
/// back between chunks, so a single-threaded scheduler in a test decides exactly when each chunk runs.
/// </remarks>
public sealed class FzfMatcher
{
    private readonly FzfQuerySettings querySettings;
    private readonly TaskScheduler scheduler;
    private readonly Lock gate = new();
    private readonly Channel<FzfMatcherEvent> events = Channel.CreateUnbounded<FzfMatcherEvent>();
    private readonly FzfResultCache cache = new();
    private FzfMatchRequest? waiting;
    private CancellationTokenSource running = new();
    private Task loop = Task.CompletedTask;
    private bool isLooping;
    private bool isStopped;
    private string searchedQuery = string.Empty;
    private FzfMatchResult latest = FzfMatchResult.Empty;

    /// <summary>Initializes a new instance of the <see cref="FzfMatcher"/> class that searches on the thread pool.</summary>
    /// <param name="querySettings">How queries are parsed and matched; positions are always on, as the ranking needs them.</param>
    public FzfMatcher(FzfQuerySettings querySettings)
        : this(querySettings, TaskScheduler.Default)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FzfMatcher"/> class that searches on <paramref name="scheduler"/>.</summary>
    /// <param name="querySettings">How queries are parsed and matched; positions are always on, as the ranking needs them.</param>
    /// <param name="scheduler">Where searches run.</param>
    public FzfMatcher(FzfQuerySettings querySettings, TaskScheduler scheduler)
    {
        ArgumentNullException.ThrowIfNull(querySettings);
        ArgumentNullException.ThrowIfNull(scheduler);
        this.querySettings = querySettings with { WithPositions = true };
        this.scheduler = scheduler;
    }

    /// <summary>Gets what the finder's loop awaits: <see cref="FzfResultsChanged"/> after each search, <see cref="FzfMatcherIdle"/> when none is left.</summary>
    public ChannelReader<FzfMatcherEvent> Events => events.Reader;

    /// <summary>Gets the latest result list, <see cref="FzfMatchResult.Empty"/> until a search finishes.</summary>
    public FzfMatchResult Latest
    {
        get
        {
            lock (gate)
            {
                return latest;
            }
        }
    }

    /// <summary>
    /// Asks for a search (fzf's <c>Matcher.Reset</c>). It replaces any request still waiting; with
    /// <paramref name="cancelRunning"/> (a query change) it also stops the search in progress, whose result is then never
    /// published; without it (new items read) that search finishes first. Ignored after <see cref="StopAsync"/>.
    /// </summary>
    /// <param name="request">The search.</param>
    /// <param name="cancelRunning">Whether the search in progress is abandoned.</param>
    public void Reset(FzfMatchRequest request, bool cancelRunning)
    {
        ArgumentNullException.ThrowIfNull(request);
        lock (gate)
        {
            if (isStopped)
            {
                return;
            }

            waiting = request;
            if (cancelRunning)
            {
                running.Cancel();
            }

            if (!isLooping)
            {
                isLooping = true;
                loop = Task.Factory.StartNew(RunAsync, CancellationToken.None, TaskCreationOptions.DenyChildAttach, scheduler).Unwrap();
            }
        }
    }

    /// <summary>Stops the matcher: cancels the search in progress, drops the waiting request and completes <see cref="Events"/>.</summary>
    /// <returns>A task that completes when the search in progress has stopped.</returns>
    public Task StopAsync()
    {
        lock (gate)
        {
            isStopped = true;
            waiting = null;
            running.Cancel();
            if (!isLooping)
            {
                events.Writer.TryComplete();
            }

            return loop;
        }
    }

    private async Task RunAsync()
    {
        while (TakeWaitingRequest() is (FzfMatchRequest request, CancellationToken cancellation))
        {
            // Stay on the matcher's scheduler between searches, so a test's scheduler sees every step.
            FzfMatchResult? result = await SearchAsync(request, cancellation).ConfigureAwait(true);
            Publish(request, result, cancellation);
        }
    }

    private (FzfMatchRequest Request, CancellationToken Cancellation)? TakeWaitingRequest()
    {
        lock (gate)
        {
            if (waiting is not FzfMatchRequest request)
            {
                isLooping = false;
                CompleteOrSignalIdle();
                return null;
            }

            waiting = null;
            running.Dispose();
            running = new CancellationTokenSource();
            return (request, running.Token);
        }
    }

    private void CompleteOrSignalIdle()
    {
        if (isStopped)
        {
            events.Writer.TryComplete();
        }
        else
        {
            events.Writer.TryWrite(new FzfMatcherIdle());
        }
    }

    private void Publish(FzfMatchRequest request, FzfMatchResult? result, CancellationToken cancellation)
    {
        lock (gate)
        {
            if (result is null || cancellation.IsCancellationRequested)
            {
                return;
            }

            latest = result;
            events.Writer.TryWrite(new FzfResultsChanged(result, request));
        }
    }

    // One search: the cached result when the items and query are unchanged, the listed items for an empty query,
    // otherwise a scan; null when cancelled.
    private async Task<FzfMatchResult?> SearchAsync(FzfMatchRequest request, CancellationToken cancellation)
    {
        cache.Prepare(request);
        string queryText = request.SearchPaused ? searchedQuery : request.QueryText;
        searchedQuery = queryText;
        if (cache.FindResult(queryText, request) is FzfMatchResult cached)
        {
            return cached;
        }

        FzfQuery query = FzfQuery.Parse(queryText, request.Nth is null ? querySettings : querySettings with { Nth = request.Nth });
        return query.IsEmpty ? Listed(request, queryText) : await ScanAsync(request, queryText, query, cancellation).ConfigureAwait(true);
    }

    // A chunked scan that gives the scheduler back after every chunk and gives up (null) as soon as it is cancelled.
    private async Task<FzfMatchResult?> ScanAsync(FzfMatchRequest request, string queryText, FzfQuery query, CancellationToken cancellation)
    {
        FzfQueryCacheKey key = FzfQueryCacheKey.For(query, querySettings.Fuzzy);
        FzfMatchScan scan = new(query, cache.Scope(key, request.Items), request.Items.Settings.Tiebreak);
        while (!scan.IsComplete)
        {
            if (cancellation.IsCancellationRequested)
            {
                return null;
            }

            scan.ScanNextChunk();
            await Task.Yield();
        }

        cache.RememberScope(key, request.Items, [.. scan.Matched.Select(match => match.Item)]);
        (IReadOnlyList<FzfMatchedItem> ordered, bool isSorted) = scan.Order(request.Sort, request.Items.Settings.Tac);
        FzfMatchResult result = Result(request, queryText, ordered, isSorted);
        cache.RememberResult(queryText, result);
        return result;
    }

    // fzf's PassMerger: the empty query lists the items in input order (reversed under --tac), unranked.
    private static FzfMatchResult Listed(FzfMatchRequest request, string queryText) =>
        Result(request, queryText, [.. request.Items.ListedWithoutQuery().Select(FzfMatchedItem.Unranked)], false);

    private static FzfMatchResult Result(FzfMatchRequest request, string queryText, IReadOnlyList<FzfMatchedItem> items, bool isSorted)
    {
        FzfItemSnapshot snapshot = request.Items;
        return new FzfMatchResult(
            items,
            queryText,
            snapshot.ListedWithoutQuery().Count(),
            isSorted,
            request.IsFinal,
            request.Revision,
            snapshot.ReadCount - snapshot.Candidates.Count);
    }
}
