using Snip.Fzf.Actions.Suspend;
using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Finder.Suspend;

[assembly: FzfFinderPart<FzfSuspendPart>]

namespace Snip.Fzf.Finder.Suspend;

/// <summary>
/// Stops the finder for the shell's job control and takes the terminal again after, as fzf 0.76.0's <c>actSigStop</c> and
/// <c>reqReinit</c> do (<c>src/terminal.go</c>, MIT).
/// </summary>
/// <param name="jobs">Stops the finder and tells when it goes on.</param>
internal sealed class FzfSuspendPart(IFzfJobControl jobs) : FzfFinderPart, IFzfSuspension
{
    private FzfFinderSession session = null!;
    private IDisposable? continueWatch;
    private volatile bool mustTakeTerminalAgain;

    /// <summary>Creates the part over the process's own job control.</summary>
    public FzfSuspendPart()
        : this(new PosixJobControl())
    {
    }

    /// <inheritdoc/>
    public override void Attach(FzfFinderSession session)
    {
        this.session = session;
        session.Services.Provide<IFzfSuspension>(this);
    }

    /// <summary>Watches for the shell continuing the finder: whatever stopped it, the shell has used the terminal since.</summary>
    public override void Show() => continueWatch = jobs.WatchContinue(() =>
    {
        mustTakeTerminalAgain = true;
        session.Work.Post(TakeTerminalAgainAsync);
    });

    /// <inheritdoc/>
    public async ValueTask SuspendAsync(CancellationToken cancellationToken)
    {
        bool wasZoomed = session.Screen.IsZoomed;
        if (wasZoomed)
        {
            await session.Screen.ZoomAsync(isZoomed: false, cancellationToken);
        }

        await session.Screen.ClearAsync(cancellationToken);
        await LendAsync(jobs.Stop, cancellationToken);
        if (wasZoomed)
        {
            await session.Screen.ZoomAsync(isZoomed: true, cancellationToken);
        }
    }

    /// <inheritdoc/>
    public override ValueTask StopAsync()
    {
        continueWatch?.Dispose();
        return ValueTask.CompletedTask;
    }

    // The signal may stop the process only after the finder took the terminal back, and the shell then changed its mode again.
    private async ValueTask TakeTerminalAgainAsync(CancellationToken cancellationToken)
    {
        if (mustTakeTerminalAgain)
        {
            await LendAsync(() => { }, cancellationToken);
        }
    }

    // As in fzf (measured) a --height finder stays on the main screen, where the shell prints below the lines it cleared.
    private async ValueTask LendAsync(Action use, CancellationToken cancellationToken)
    {
        ValueTask UseAsync(CancellationToken unused)
        {
            use();
            mustTakeTerminalAgain = false;
            return ValueTask.CompletedTask;
        }

        await (session.Display.Look.Layout.IsFullscreen
            ? session.LendTerminalAsync(UseAsync, cancellationToken)
            : session.LendTerminalKeepingScreenAsync(UseAsync, cancellationToken));

        // Whatever used the terminal may have left the cursor in any column.
        await session.Screen.ClearAsync(cancellationToken);
    }
}
