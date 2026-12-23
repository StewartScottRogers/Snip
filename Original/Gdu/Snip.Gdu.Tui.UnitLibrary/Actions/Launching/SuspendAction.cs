namespace Snip.Gdu.Tui.Actions.Launching;

/// <summary>Gives the terminal back to the shell that started the UI and stops, until the shell continues it; does nothing on Windows, which has no job control.</summary>
/// <param name="jobControl">Stops the process.</param>
internal sealed class SuspendAction(IJobControl jobControl) : IKeyAction
{
    /// <inheritdoc/>
    public void Run(TuiSession session)
    {
        if (session.Machine.IsWindows)
        {
            return;
        }

        string? failure = null;
        session.GiveTerminalBackWhile(() => failure = jobControl.Stop());
        if (failure is not null)
        {
            session.ShowError("Error sending STOP signal: " + failure);
        }
    }
}
