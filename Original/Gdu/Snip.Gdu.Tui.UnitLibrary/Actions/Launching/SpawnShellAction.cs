using Snip.Gdu.Analysis;
using Snip.Gdu.Tui.Processes;

namespace Snip.Gdu.Tui.Actions.Launching;

/// <summary>Runs a shell in the listed directory on the terminal, as gdu's <c>spawnShell</c>. The process stays in that directory afterwards.</summary>
internal sealed class SpawnShellAction : IKeyAction
{
    /// <inheritdoc/>
    public void Run(TuiSession session)
    {
        if (session.Browser.ListsArchive)
        {
            session.ShowError("Spawning shell is not supported in archives");
        }
        else if (session.Options.LaunchingIsDisabled)
        {
            session.ShowMessage(" Shell spawning is disabled!");
        }
        else if (session.Browser.Current is null)
        {
            // An error in place of a listing: there is no directory.
        }
        else if (DiskItemOrder.IsVirtualTop(session.Browser.Current))
        {
            session.ShowMessage("Shell cannot be spawned at the virtual top level directory");
        }
        else if (FailureToMove(session) is string failure)
        {
            session.ShowError("Error changing directory: " + failure);
        }
        else
        {
            RunShell(session);
        }
    }

    private static string? FailureToMove(TuiSession session)
    {
        try
        {
            session.Machine.ChangeWorkingDirectory(session.Browser.CurrentPath);
            return null;
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return failure.Message;
        }
    }

    private static void RunShell(TuiSession session)
    {
        ShellProgram shell = ShellProgram.Choose(session.Options.Shell, session.Machine.ReadVariable, session.Machine.IsWindows);
        string? failure = shell.Refusal;
        if (failure is null)
        {
            session.GiveTerminalBackWhile(() => failure = session.Machine.ChildProcesses.RunOnTerminal(new ChildProcessRequest(shell.Name)).Failure);
        }

        if (failure is not null)
        {
            session.ShowError("Error executing shell: " + failure);
        }
    }
}
