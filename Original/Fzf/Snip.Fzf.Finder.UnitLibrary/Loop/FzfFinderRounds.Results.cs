using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Session.Matching;
using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Finder.Loop;

/// <content>New candidates and results, translated from fzf 0.76.0's <c>UpdateCount</c> and <c>UpdateList</c>.</content>
internal sealed partial class FzfFinderRounds
{
    private readonly List<FzfBindingTrigger> eventsBeforeStart = [];

    /// <summary>Gets or sets what refreshed candidates may still have to do before the finder shows itself; <see langword="null"/> once it has.</summary>
    public FzfFinderStart? Start { get; set; }

    /// <summary>Gets or sets the item the cursor goes to with the next results, whatever <c>--track</c> says (<c>change-header-lines</c>); <see langword="null"/> for none.</summary>
    public int? CursorItemIndex { get; set; }

    /// <summary>Gets or sets a value indicating whether marks on items the query does not match are dropped with the results of the next revision (<c>change-with-nth</c>).</summary>
    public bool DropsUnmatchedMarks { get; set; }

    /// <summary>Searches refreshed candidates and shows their count.</summary>
    /// <param name="cancellationToken">Cancelled when the finder is interrupted.</param>
    /// <returns>A task that ends when all is done.</returns>
    public async ValueTask ShowCandidatesAsync(CancellationToken cancellationToken)
    {
        session.Search.SearchNewCandidates();
        session.Display.IsDrawPending = true;
        if (Start is not null)
        {
            await Start.OnCandidatesAsync(cancellationToken);
        }
    }

    /// <summary>Shows new results, then raises <c>load</c>, <c>zero</c> or <c>one</c>, <c>result</c> and <c>result-final</c> as they apply.</summary>
    /// <param name="results">The results.</param>
    /// <param name="cancellationToken">Cancelled when the finder is interrupted.</param>
    /// <returns>A task that ends when the actions have run.</returns>
    public async ValueTask ShowResultsAsync(FzfMatchResult results, CancellationToken cancellationToken)
    {
        bool isFinal = IsFinal(results);
        ApplyKeepingRow(session.List.Receive(session.Candidates.WithFirstKeptIndex(results with { IsFinal = isFinal })));
        bool isHeldBack = isFinal && EndWait();
        eventsBeforeStart.AddRange([.. LoadEvent(results), .. ResultEvents(results.Count, isFinal)]);
        if (Start is not null)
        {
            await Start.OnResultsAsync(cancellationToken);
        }

        if (Start is null)
        {
            await RaiseHeldEventsAsync(cancellationToken);
        }

        if (isHeldBack)
        {
            // An event raised above has run them already, and then this round is empty.
            await session.Dispatcher.DispatchHeldBackActionsAsync(cancellationToken);
            await FinishAsync(cancellationToken);
        }
    }

    /// <summary>Raises the events that waited for the finder to show itself.</summary>
    /// <param name="cancellationToken">Cancelled when the finder is interrupted.</param>
    /// <returns>A task that ends when the actions have run.</returns>
    public ValueTask RaiseHeldEventsAsync(CancellationToken cancellationToken)
    {
        FzfBindingTrigger[] events = [.. eventsBeforeStart];
        eventsBeforeStart.Clear();
        return RaiseAsync(events, cancellationToken);
    }

    private bool EndWait()
    {
        session.Search.Finish();
        return session.Dispatcher.ReportSearchFinished();
    }

    // Only the last search asked for has every item: an older one, or one of candidates a reload replaces, is not what wait waits for.
    private bool IsFinal(FzfMatchResult results) => IsOfEveryItemRead(results) && !session.Candidates.IsReading;

    private bool IsOfEveryItemRead(FzfMatchResult results) => results.IsFinal && session.Search.AreResultsCurrent;

    private FzfBindingTrigger[] LoadEvent(FzfMatchResult results)
    {
        if (!session.Candidates.IsLoadPending || !IsOfEveryItemRead(results))
        {
            return [];
        }

        session.Candidates.TakeLoad();
        return [FzfTriggerEvents.Load];
    }

    private static FzfBindingTrigger[] ResultEvents(int count, bool isFinal) => (isFinal, count) switch
    {
        (false, _) => [FzfTriggerEvents.Result],
        (true, 0) => [FzfTriggerEvents.Zero, FzfTriggerEvents.Result, FzfTriggerEvents.ResultFinal],
        (true, 1) => [FzfTriggerEvents.One, FzfTriggerEvents.Result, FzfTriggerEvents.ResultFinal],
        _ => [FzfTriggerEvents.Result, FzfTriggerEvents.ResultFinal],
    };

    // A tracked item keeps its row on the screen; when the item is gone the cursor keeps its own row instead.
    private void ApplyKeepingRow(FzfMatchResult results)
    {
        FzfSelection selection = session.Selection;
        int row = selection.Cursor - session.Display.Offset;
        int cursor = selection.Cursor;
        bool wasTrackingCurrent = selection.Tracking.IsCurrent;
        int? tracked = CursorItemIndex ?? TrackedIndex(results);
        DropsUnmatchedMarks &= !ApplyResults(results);
        if (tracked is int item)
        {
            KeepRow(item, row, cursor, wasTrackingCurrent);
        }
    }

    private void KeepRow(int trackedItem, int row, int cursor, bool wasTrackingCurrent)
    {
        FzfSelection selection = session.Selection;
        if (selection.Current?.Index == trackedItem)
        {
            session.Display.Offset = selection.Cursor - row;
        }
        else if (wasTrackingCurrent)
        {
            selection.SetCursor(row);
            session.Display.Offset = 0;
        }
        else if (cursor > selection.Results.Count)
        {
            selection.SetCursor(selection.Results.Count - Math.Min(selection.Results.Count, session.Display.MaxItems) + row);
        }
    }

    // Shows the results and tells whether they brought a new revision and unmarked what it does not match.
    private bool ApplyResults(FzfMatchResult results)
    {
        FzfSelection selection = session.Selection;
        bool dropsMarks = DropsUnmatchedMarks && selection.Results.Revision != results.Revision;
        selection.ApplyResults(results, endsReload: !session.Search.AreResultsFromBeforeReload);
        if (CursorItemIndex is int item && results.FindIndex(item) is >= 0 and int position)
        {
            selection.SetCursor(position);
        }

        CursorItemIndex = null;
        if (dropsMarks)
        {
            selection.Marks.Where(marked => !session.List.IsMatch(marked.Index)).ToList().ForEach(marked => selection.Deselect(marked));
        }

        return dropsMarks;
    }

    private int? TrackedIndex(FzfMatchResult results)
    {
        FzfSelection selection = session.Selection;
        if (selection.Tracking.IsDisabled || selection.IsTrackBlocked || !selection.Results.Revision.IsCompatibleWith(results.Revision))
        {
            return null;
        }

        return (selection.Current ?? results.First)?.Index;
    }
}
