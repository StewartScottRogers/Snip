using System.Text;
using Snip.Fzf.Actions.Commands;
using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Process.Running;

namespace Snip.Fzf.Finder.Execution;

/// <summary>
/// The command of <c>become</c>: it runs once the finder has ended and restored the terminal, and the finder exits with its exit
/// code. fzf 0.76.0 replaces its own process with it (<c>Executor.Become</c>, <c>src/util/util_unix.go</c>, MIT); here it is a child.
/// </summary>
/// <param name="session">The finder's state.</param>
/// <param name="commands">Makes the child process.</param>
internal sealed class FzfBecomeCommand(FzfFinderSession session, FzfShellCommands commands)
{
    /// <summary>fzf's exit code when the shell cannot be started, whatever the reason (measured).</summary>
    private const int ShellNotStarted = 127;

    /// <summary>Ends the finder with the command.</summary>
    /// <param name="request">The command.</param>
    public void Request(FzfBecomeRequest request)
    {
        IReadOnlyList<KeyValuePair<string, string>> environment = commands.ReadEnvironment();
        session.Ending.RequestEnd(cancellationToken => RunAsync(request.Command, environment, cancellationToken));
    }

    private async ValueTask<int> RunAsync(string command, IReadOnlyList<KeyValuePair<string, string>> environment, CancellationToken cancellationToken)
    {
        FzfProcessRequest process = await commands.ProcessOfAsync(command, environment, cancellationToken);
        process = process with
        {
            StandardInputMode = FzfInputMode.Terminal,
            StandardOutput = FzfOutputMode.Inherit,
            StandardError = FzfOutputMode.Inherit,
            ReplacesFinder = true,
        };
        FzfProcessResult result = await session.Request.ProcessRunner.RunAsync(process, cancellationToken);
        if (result.StartFailure is null)
        {
            return result.ExitCode;
        }

        await session.Request.ErrorOutput.WriteAsync(Encoding.UTF8.GetBytes($"fzf (become): {result.StartFailure}\n"), cancellationToken);
        return ShellNotStarted;
    }
}
