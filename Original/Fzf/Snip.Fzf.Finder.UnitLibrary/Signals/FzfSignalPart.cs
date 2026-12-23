using Snip.Fzf.Actions.Selection;
using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Finder.Signals;

[assembly: FzfFinderPart<FzfSignalPart>]

namespace Snip.Fzf.Finder.Signals;

/// <summary>
/// Ends a finder that is shown as <c>abort</c> does when a signal asks for it, so the screen is left clean and the exit code is
/// 130, as fzf 0.76.0 does (<c>src/terminal.go</c>, MIT). An interrupt while the finder waits for a command is the command's.
/// A signal that comes while the terminal is asked at startup ends the finder once that is done, as in fzf (measured).
/// </summary>
/// <param name="signals">Tells of the signals.</param>
internal sealed class FzfSignalPart(IFzfEndSignals signals) : FzfFinderPart
{
    private FzfFinderSession session = null!;
    private IDisposable? watch;

    /// <summary>Creates the part over the process's own signals.</summary>
    public FzfSignalPart()
        : this(new PosixEndSignals())
    {
    }

    /// <inheritdoc/>
    public override void Attach(FzfFinderSession session) => this.session = session;

    /// <inheritdoc/>
    public override void BeforeShow() => watch = signals.Watch(() => session.Commands.IsRunning, () => session.Work.Post(End));

    /// <inheritdoc/>
    public override ValueTask StopAsync()
    {
        watch?.Dispose();
        return ValueTask.CompletedTask;
    }

    private ValueTask End(CancellationToken cancellationToken)
    {
        session.Ending.RequestExit(FzfExitRequest.Abort);
        return ValueTask.CompletedTask;
    }
}
