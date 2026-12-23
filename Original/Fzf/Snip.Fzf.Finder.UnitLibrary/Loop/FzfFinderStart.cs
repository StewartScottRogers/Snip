using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Selection;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Render.Layout;
using Snip.Fzf.Session.Items;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Finder.Loop;

/// <summary>
/// Shows the finder when <see cref="FzfStartDecision"/> says so: takes the terminal, raises <c>start</c>, starts the
/// <c>every(N)</c> timers and only then reads keys, as fzf 0.76.0's <c>Terminal.Loop</c> begins (<c>src/terminal.go</c>, MIT).
/// </summary>
internal sealed class FzfFinderStart : IDisposable
{
    private readonly FzfFinderSession session;
    private readonly FzfAdaptiveHeight? adaptiveHeight;
    private readonly FzfStartDecision decision;
    private readonly List<FzfFinderTimer> timers = [];

    /// <summary>Creates the start of a finder that is not shown yet.</summary>
    /// <param name="session">The finder's state.</param>
    public FzfFinderStart(FzfFinderSession session)
    {
        this.session = session;
        FzfLayoutSettings layout = session.Display.Look.Layout;
        adaptiveHeight = layout.Height is { Adaptive: true } ? new FzfAdaptiveHeight(session.Request.Terminal.Size, layout) : null;
        decision = new FzfStartDecision(session.Options, adaptiveHeight?.MostItems);
    }

    /// <summary>Gets a value indicating whether the finder is shown before anything is read.</summary>
    public bool IsAtOnce => decision.StartsAtOnce;

    /// <summary>Shows the finder when the candidates read so far are enough.</summary>
    /// <param name="cancellationToken">Cancelled when the finder is interrupted.</param>
    /// <returns>A task that ends when the finder is shown, or at once.</returns>
    public ValueTask OnCandidatesAsync(CancellationToken cancellationToken) =>
        ActAsync(decision.OnCandidates(session.Candidates.Count, !session.Candidates.IsReading), cancellationToken);

    /// <summary>Shows the finder, or ends it without showing it, when the results so far settle it.</summary>
    /// <param name="cancellationToken">Cancelled when the finder is interrupted.</param>
    /// <returns>A task that ends when the finder is shown, or at once.</returns>
    public ValueTask OnResultsAsync(CancellationToken cancellationToken) =>
        ActAsync(decision.OnResults(session.Selection.MatchedCount, session.Candidates.Count, session.Selection.Results.IsFinal), cancellationToken);

    /// <summary>Shows the finder.</summary>
    /// <param name="cancellationToken">Cancelled when the finder is interrupted.</param>
    /// <returns>A task that ends when keys are being read.</returns>
    public async ValueTask ShowAsync(CancellationToken cancellationToken)
    {
        session.Rounds.Start = null;
        if (adaptiveHeight is not null)
        {
            int items = session.Candidates.Count;
            session.Display.RowsOf = rows => adaptiveHeight.RowsFor(items, rows);
        }

        session.Display.Fit(session.Request.Terminal.Size);
        foreach (FzfFinderPart part in session.Request.Parts)
        {
            part.BeforeShow();
        }

        IReadOnlyList<FzfTerminalEvent> typed = await session.Screen.StartAsync(session.Display.Size.Rows, cancellationToken);
        foreach (FzfFinderPart part in session.Request.Parts)
        {
            part.Show();
        }

        StartTimers();
        await session.Rounds.RaiseAsync([FzfTriggerEvents.Start], cancellationToken);
        await session.Rounds.RaiseHeldEventsAsync(cancellationToken);
        session.Reader.Start(typed);
    }

    /// <summary>Stops the timers.</summary>
    public void Dispose() => timers.ForEach(timer => timer.Dispose());

    private void StartTimers()
    {
        foreach (TimeSpan interval in session.Dispatcher.Keymap.TimerIntervals)
        {
            FzfBindingTrigger trigger = FzfBindingTrigger.Every(interval);
            FzfFinderTimer timer = new(session.Work, session.Request.TimeProvider, cancellationToken => session.Rounds.TickAsync(trigger, cancellationToken));
            timer.StartRepeating(interval);
            timers.Add(timer);
        }
    }

    private ValueTask ActAsync(FzfStartChoice choice, CancellationToken cancellationToken)
    {
        if (choice == FzfStartChoice.Start)
        {
            return ShowAsync(cancellationToken);
        }

        if (choice == FzfStartChoice.PrintAndEnd)
        {
            IReadOnlyList<FzfSessionItem> items = [.. session.Selection.Results.Items.Select(matched => matched.Item)];
            FzfExitKind kind = items.Count == 0 ? FzfExitKind.NoMatch : FzfExitKind.Accepted;
            session.Ending.RequestExit(new FzfExitRequest(kind, session.Options.Query ?? string.Empty, items, null));
        }

        return ValueTask.CompletedTask;
    }
}
