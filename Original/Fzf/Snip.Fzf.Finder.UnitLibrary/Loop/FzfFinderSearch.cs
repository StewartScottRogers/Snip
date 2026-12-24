using Snip.Fzf.Actions.Editing;
using Snip.Fzf.Actions.Selection;
using Snip.Fzf.Options;
using Snip.Fzf.Query;
using Snip.Fzf.Session.Matching;

namespace Snip.Fzf.Finder.Loop;

/// <summary>Searches the candidates in the background whenever they, the query or a search switch change, and brings the results to the loop.</summary>
internal sealed class FzfFinderSearch : IFzfSearchSwitches
{
    private readonly FzfMatcher matcher;
    private readonly FzfCandidates candidates;
    private readonly FzfSearchInput input;
    private readonly FzfFinderWork work;
    private readonly List<FzfMatchRequest> expected = [];
    private FzfSearchQuery searched;
    private int expectedBeforeReload;
    private bool mustSearchAgain;
    private bool isSearching = true;

    /// <summary>Creates a search that has not started.</summary>
    /// <param name="matcher">The matcher.</param>
    /// <param name="candidates">What is searched.</param>
    /// <param name="input">What is searched for.</param>
    /// <param name="work">The loop's queue.</param>
    public FzfFinderSearch(FzfMatcher matcher, FzfCandidates candidates, FzfSearchInput input, FzfFinderWork work)
    {
        this.matcher = matcher;
        this.candidates = candidates;
        this.input = input;
        this.work = work;
        searched = AskedFor();
    }

    /// <inheritdoc/>
    public bool IsSorted { get; set; }

    /// <inheritdoc/>
    public bool IsSearchPaused { get; set; }

    /// <summary>Gets or sets the fields the query is matched on (<c>--nth</c>); none for the whole line.</summary>
    public IReadOnlyList<FzfFieldRange> Nth
    {
        get;
        set
        {
            field = value;
            candidates.BeginRevision();
        }
    } = [];

    /// <inheritdoc/>
    public void SearchAgain() => mustSearchAgain = true;

    /// <summary>
    /// Gets a value indicating whether <c>wait</c> has something to wait for: a search under way or asked for, <c>search(...)</c>
    /// included, or candidates still being read. A changed query is for the dispatcher to see.
    /// </summary>
    public bool IsPending => isSearching || mustSearchAgain || (input.OverrideText is not null && AskedFor() != searched);

    /// <summary>Gets a value indicating whether the results that came last are those of the last search asked for, and not of one before it.</summary>
    public bool AreResultsCurrent => expected.Count == 0;

    /// <summary>Gets a value indicating whether the results that came last are of a search asked for before the last <c>reload</c>.</summary>
    public bool AreResultsFromBeforeReload { get; private set; }

    /// <summary>Notes that the final results of the last search are shown.</summary>
    public void Finish() => isSearching = false;

    /// <summary>Tells that candidates are about to be read again, so <c>wait</c> waits for the results of all of them.</summary>
    public void AwaitResults()
    {
        isSearching = true;
        expectedBeforeReload = expected.Count;
    }

    /// <summary>
    /// Hands the results of each search to the loop until the matcher stops, but not those of a search given up since: whether
    /// the matcher was still searching or its results were already on their way, they are never shown (ADR-0325).
    /// </summary>
    /// <param name="onResults">The step the loop runs for results.</param>
    /// <returns>A task that ends with the matcher.</returns>
    public async Task ReceiveAsync(Func<FzfMatchResult, CancellationToken, ValueTask> onResults)
    {
        await foreach (FzfMatcherEvent matcherEvent in matcher.Events.ReadAllAsync())
        {
            if (matcherEvent is FzfResultsChanged changed)
            {
                work.Post(cancellationToken => IsExpected(changed.Request) ? onResults(changed.Result, cancellationToken) : ValueTask.CompletedTask);
            }
        }
    }

    /// <summary>
    /// Searches again after a round of actions when the text to search changed or an action asked for it. A search still running is given
    /// up. As in fzf a changed query is searched even when <c>search(...)</c> had searched that text, so <c>wait</c> gets its results.
    /// </summary>
    public void SearchIfChanged()
    {
        if (AskedFor() == searched && !mustSearchAgain)
        {
            return;
        }

        candidates.Refresh();
        expected.Clear();
        expectedBeforeReload = 0;
        Start(cancelRunning: true);
    }

    /// <summary>Searches the refreshed candidates once the search still running has ended.</summary>
    public void SearchNewCandidates() => Start(cancelRunning: false);

    /// <summary>Stops the matcher.</summary>
    /// <returns>A task that ends when no search runs.</returns>
    public Task StopAsync() => matcher.StopAsync();

    private void Start(bool cancelRunning)
    {
        FzfSearchQuery query = input.Read(IsSearchPaused);
        searched = AskedFor();
        mustSearchAgain = false;
        isSearching = true;
        FzfMatchRequest request = new(candidates.Snapshot, query.Text)
        {
            Sort = IsSorted,
            IsFinal = !candidates.IsReading,
            SearchPaused = query.SearchPaused,
            Nth = Nth,
            Revision = candidates.Revision,
        };
        expected.Add(request);
        matcher.Reset(request, cancelRunning);
    }

    // Results come in the order of their searches, and a search that another replaced before it ran gives none.
    private bool IsExpected(FzfMatchRequest request)
    {
        int position = expected.FindIndex(search => ReferenceEquals(search, request));
        if (position < 0)
        {
            return false;
        }

        expected.RemoveRange(0, position + 1);
        AreResultsFromBeforeReload = position < expectedBeforeReload;
        expectedBeforeReload = Math.Max(0, expectedBeforeReload - position - 1);
        return true;
    }

    // The query, or the text search(...) set in its place, told apart even when they are the same text.
    private FzfSearchQuery AskedFor() => input.Read(searchDisabled: true);
}
