using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Loading;
using Snip.Gdu.Tui.Terminal;
using Snip.TerminalDevices;

namespace Snip.Gdu.Tui;

/// <summary>gdu 6.0.0's terminal UI: the directory listing one browses with the keys.</summary>
/// <param name="options">What it shows and how.</param>
/// <param name="machine">The machine it runs on.</param>
public sealed class GduTui(GduTuiOptions options, TuiMachine machine)
{
    /// <summary>Scans while showing the progress, then lists the result until the user quits.</summary>
    /// <param name="scan">The scan.</param>
    /// <param name="cancellationToken">Ends the UI.</param>
    /// <returns>How the UI ended. A scan still running then is told to stop, not waited for.</returns>
    public GduTuiOutcome Scan(ScanTreeLoad scan, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scan);
        return Run(
            session =>
            {
                session.StartScan(scan);
                return Task.Run(scan.Run, CancellationToken.None);
            },
            scan.Stop,
            cancellationToken);
    }

    /// <summary>Lists a tree, or shows why there is none, until the user quits.</summary>
    /// <param name="loaded">The tree or the error.</param>
    /// <param name="cancellationToken">Ends the UI.</param>
    /// <returns>How the UI ended.</returns>
    public GduTuiOutcome Browse(TreeLoadResult loaded, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(loaded);
        return Run(_ => Task.FromResult(loaded), () => { }, cancellationToken);
    }

    private GduTuiOutcome Run(Func<TuiSession, Task<TreeLoadResult>> startLoading, Action stopLoading, CancellationToken cancellationToken)
    {
        TerminalScreen screen;
        try
        {
            screen = new TerminalScreen(machine.OpenTerminal(), machine);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return new GduTuiOutcome { Error = failure.Message };
        }

        using (screen)
        {
            TuiSession session = new(options, machine.Clock);
            Task<TreeLoadResult> loading = startLoading(session);
            try
            {
                return Loop(screen, session, loading, cancellationToken);
            }
            finally
            {
                stopLoading();
            }
        }
    }

    private static GduTuiOutcome Loop(TerminalScreen screen, TuiSession session, Task<TreeLoadResult> loading, CancellationToken cancellationToken)
    {
        bool isLoaded = false;
        while (session.Outcome is null)
        {
            if (!isLoaded && loading.IsCompleted)
            {
                session.Finish(loading.GetAwaiter().GetResult());
                isLoaded = true;
            }

            DrawAndPress(screen, session);
            if (cancellationToken.IsCancellationRequested)
            {
                session.QuitNow();
            }
        }

        return session.Outcome;
    }

    private static void DrawAndPress(TerminalScreen screen, TuiSession session)
    {
        TerminalDeviceSize size = screen.Size;
        screen.Show(session.Draw(size.Columns, size.Rows));
        foreach (KeyPress key in screen.ReadKeys().TakeWhile(_ => session.Outcome is null))
        {
            session.Press(key);
        }
    }
}
