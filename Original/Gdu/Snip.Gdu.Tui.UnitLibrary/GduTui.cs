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
        return Run(session => session.Scan(scan, session.List), cancellationToken);
    }

    /// <summary>Lists a tree, or shows why there is none, until the user quits.</summary>
    /// <param name="loaded">The tree or the error.</param>
    /// <param name="cancellationToken">Ends the UI.</param>
    /// <returns>How the UI ended.</returns>
    public GduTuiOutcome Browse(TreeLoadResult loaded, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(loaded);
        return Run(session => session.List(loaded), cancellationToken);
    }

    private GduTuiOutcome Run(Action<TuiSession> start, CancellationToken cancellationToken)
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
            TuiSession session = new(options, machine, screen.TryGiveBackWhile);
            start(session);
            try
            {
                return Loop(screen, session, cancellationToken);
            }
            finally
            {
                session.StopScan();
            }
        }
    }

    private static GduTuiOutcome Loop(TerminalScreen screen, TuiSession session, CancellationToken cancellationToken)
    {
        while (session.Outcome is null)
        {
            session.FinishWork();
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
