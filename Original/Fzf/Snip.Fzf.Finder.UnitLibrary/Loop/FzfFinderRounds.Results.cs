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
        ApplyKeepingRow(session.Candidates.WithFirstKeptIndex(results));
        bool isHeldBack = results.IsFinal && EndWait();
        eventsBeforeStart.AddRange(EventsOf(results));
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

    private IEnumerable<FzfBindingTrigger> EventsOf(FzfMatchResult results)
    {
        if (session.Candidates.IsLoadPending)
        {
            session.Candidates.TakeLoad();
            yield return FzfTriggerEvents.Load;
        }

        bool isReading = session.Candidates.IsReading;
        if (!isReading && results.Count <= 1)
        {
            yield return results.Count == 0 ? FzfTriggerEvents.Zero : FzfTriggerEvents.One;
        }

        yield return FzfTriggerEvents.Result;
        if (!isReading)
        {
            yield return FzfTriggerEvents.ResultFinal;
        }
    }

    // A tracked item keeps its row on the screen; when the item is gone the cursor keeps its own row instead.
    private void ApplyKeepingRow(FzfMatchResult results)
    {
        FzfSelection selection = session.Selection;
        int row = selection.Cursor - session.Display.Offset;
        int cursor = selection.Cursor;
        bool wasTrackingCurrent = selection.Tracking.IsCurrent;
        int? tracked = TrackedIndex(results);
        selection.ApplyResults(results);
        if (tracked is null)
        {
            return;
        }

        if (selection.Current?.Index == tracked)
        {
            session.Display.Offset = selection.Cursor - row;
        }
        else if (wasTrackingCurrent)
        {
            selection.SetCursor(row);
            session.Display.Offset = 0;
        }
        else if (cursor > results.Count)
        {
            selection.SetCursor(results.Count - Math.Min(results.Count, session.Display.MaxItems) + row);
        }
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
