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
    private string searchedText;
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
        searchedText = input.Read(searchDisabled: false).Text;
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

    /// <summary>Gets a value indicating whether <c>wait</c> has something to wait for: a search under way or asked for, or candidates still being read.</summary>
    public bool IsPending => isSearching || mustSearchAgain;

    /// <summary>Notes that a final result is shown.</summary>
    public void Finish() => isSearching = false;

    /// <summary>Tells that candidates are about to be read again, so <c>wait</c> waits for the results of all of them.</summary>
    public void AwaitResults() => isSearching = true;

    /// <summary>Hands each search's results to the loop until the matcher stops.</summary>
    /// <param name="onResults">The step the loop runs for results.</param>
    /// <returns>A task that ends with the matcher.</returns>
    public async Task ReceiveAsync(Func<FzfMatchResult, CancellationToken, ValueTask> onResults)
    {
        await foreach (FzfMatcherEvent matcherEvent in matcher.Events.ReadAllAsync())
        {
            if (matcherEvent is FzfResultsChanged changed)
            {
                work.Post(cancellationToken => onResults(changed.Result, cancellationToken));
            }
        }
    }

    /// <summary>Searches again after a round of actions when the text to search changed or an action asked for it. A search still running is given up.</summary>
    public void SearchIfChanged()
    {
        string text = input.Read(IsSearchPaused).Text;
        if (text == searchedText && !mustSearchAgain)
        {
            return;
        }

        candidates.Refresh();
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
        searchedText = query.Text;
        mustSearchAgain = false;
        isSearching = true;
        matcher.Reset(
            new FzfMatchRequest(candidates.Snapshot, query.Text)
            {
                Sort = IsSorted,
                IsFinal = !candidates.IsReading,
                SearchPaused = query.SearchPaused,
                Nth = Nth,
                Revision = candidates.Revision,
            },
            cancelRunning);
    }
}
