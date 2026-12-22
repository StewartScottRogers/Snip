using Snip.Fzf.Actions.Transform;
using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Process.Running;

namespace Snip.Fzf.Finder.Execution;

/// <summary>Makes the child processes of the finder's commands: through its shell, with the <c>FZF_*</c> variables as they are now.</summary>
/// <param name="session">The finder's state.</param>
internal sealed class FzfShellCommands(FzfFinderSession session)
{
    private FzfShell? resolved;

    /// <summary>Reads the <c>FZF_*</c> variables a command gets.</summary>
    /// <returns>The variables.</returns>
    public IReadOnlyList<KeyValuePair<string, string>> ReadEnvironment() =>
        FzfChildEnvironment.For(session.Services.Get<IFzfChildEnvironmentSource>().ReadEnvironmentState(), forPreview: false);

    /// <summary>The shell, its program looked up once where Windows needs that; every part then gets it from the services.</summary>
    /// <param name="cancellationToken">Cancels the look-up.</param>
    /// <returns>The shell.</returns>
    public async ValueTask<FzfShell> ShellAsync(CancellationToken cancellationToken)
    {
        if (resolved is null)
        {
            resolved = await session.Services.Get<FzfShell>().WithWindowsProgramPathAsync(session.Request.ProcessRunner, cancellationToken);
            session.Services.Provide(resolved);
        }

        return resolved;
    }

    /// <summary>The process of a command that stays in the finder's process group.</summary>
    /// <param name="command">The command, its placeholders replaced.</param>
    /// <param name="environment">The variables from <see cref="ReadEnvironment"/>.</param>
    /// <param name="cancellationToken">Cancels the shell's look-up.</param>
    /// <returns>The process, reading nothing and its output thrown away.</returns>
    public async ValueTask<FzfProcessRequest> ProcessOfAsync(string command, IReadOnlyList<KeyValuePair<string, string>> environment, CancellationToken cancellationToken)
    {
        FzfShell shell = await ShellAsync(cancellationToken);
        return new FzfProcessRequest(shell.CommandLineFor(command, ownProcessGroup: false))
        {
            Environment = environment,
            StandardOutput = FzfOutputMode.Discard,
            StandardError = FzfOutputMode.Discard,
        };
    }
}
