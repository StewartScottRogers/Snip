using Snip.Fzf.Actions.Commands;
using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Process.Running;

namespace Snip.Fzf.Finder.Execution;

/// <summary>
/// The command of <c>execute</c> or <c>execute-silent</c>, which the finder waits for, as fzf 0.76.0's <c>executeCommand</c> does
/// (<c>src/terminal.go</c>, MIT). Its exit code, and a shell that cannot start, are ignored.
/// </summary>
/// <param name="session">The finder's state.</param>
/// <param name="commands">Makes the child process.</param>
internal sealed class FzfWaitedCommand(FzfFinderSession session, FzfShellCommands commands)
{
    /// <summary>fzf's <c>blockDuration</c>: how long a silent command runs before the finder gives the terminal back, so that Ctrl-C ends the command.</summary>
    public static readonly TimeSpan LongestWaitInRawMode = TimeSpan.FromSeconds(1);

    /// <summary>Runs the command.</summary>
    /// <param name="request">The command, and whether it gets the terminal.</param>
    /// <param name="cancellationToken">Kills the command.</param>
    /// <returns>A task that ends when the command has ended and the finder has the terminal.</returns>
    public async ValueTask RunAsync(FzfExecuteRequest request, CancellationToken cancellationToken)
    {
        FzfProcessRequest process = await commands.ProcessOfAsync(request.Command, commands.ReadEnvironment(), cancellationToken);
        if (request.IsSilent)
        {
            await RunSilentlyAsync(process, cancellationToken);
            return;
        }

        process = process with
        {
            StandardInputMode = FzfInputMode.Terminal,
            StandardOutput = FzfOutputMode.InheritOrTerminal,
            StandardError = FzfOutputMode.InheritOrTerminal,
        };
        await session.LendTerminalAsync(async token => await session.Request.ProcessRunner.RunAsync(process, token), cancellationToken);
    }

    private async ValueTask RunSilentlyAsync(FzfProcessRequest process, CancellationToken cancellationToken)
    {
        Task running = session.Request.ProcessRunner.RunAsync(process, cancellationToken);
        try
        {
            await running.WaitAsync(LongestWaitInRawMode, session.Request.TimeProvider, CancellationToken.None);
        }
        catch (TimeoutException)
        {
            await session.LendTerminalKeepingScreenAsync(_ => new ValueTask(running), cancellationToken);
        }
    }
}
