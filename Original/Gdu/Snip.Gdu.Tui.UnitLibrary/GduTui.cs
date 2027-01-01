using Snip.Gdu.Report.Devices;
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

    /// <summary>Reads a tree while showing that it does, then lists it, or shows why there is none, until the user quits.</summary>
    /// <param name="read">Reads the tree, on another thread.</param>
    /// <param name="cancellationToken">Ends the UI.</param>
    /// <returns>How the UI ended. A read still running then is not waited for.</returns>
    public GduTuiOutcome Read(Func<TreeLoadResult> read, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(read);
        return Run(session => ReadingBox.Open(session, read), cancellationToken);
    }

    /// <summary>Lists disks, of which the user chooses one to scan, until the user quits.</summary>
    /// <param name="disks">The disks. The UI reads them again itself (<see cref="GduTuiOptions.Disks"/>, which has to be set).</param>
    /// <param name="cancellationToken">Ends the UI.</param>
    /// <returns>How the UI ended.</returns>
    public GduTuiOutcome ShowDisks(IReadOnlyList<MountedDisk> disks, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(disks);
        return Run(session => session.Disks!.Open(disks), cancellationToken);
    }

    private GduTuiOutcome Run(Action<TuiSession> start, CancellationToken cancellationToken)
    {
        TerminalScreen screen;
        try
        {
            screen = new TerminalScreen(machine.OpenTerminal(), machine, options.UseMouse);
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
                session.Finish();
            }
        }
    }

    private static GduTuiOutcome Loop(TerminalScreen screen, TuiSession session, CancellationToken cancellationToken)
    {
        while (session.Outcome is null)
        {
            session.FinishWork();
            DrawAndPress(screen, session);
            ReceiveSignals(screen, session);
            if (cancellationToken.IsCancellationRequested)
            {
                session.QuitNow();
            }
        }

        return session.Outcome;
    }

    // A signal comes before the lost terminal: closing a terminal sends one, and gdu then ends by whichever it sees first.
    private static void ReceiveSignals(TerminalScreen screen, TuiSession session)
    {
        while (session.Outcome is null && screen.TryTakeSignal(out bool isInterrupt))
        {
            session.ReceiveSignal(isInterrupt);
        }

        if (session.Outcome is null && screen.IsLost)
        {
            session.EndWithoutTerminal();
        }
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
