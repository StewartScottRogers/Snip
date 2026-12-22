using Snip.Command.Abstractions;
using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Options;
using Snip.Fzf.Options.Typed.Walker;
using Snip.Fzf.Process.Running;
using Snip.Fzf.Source.Commands;
using Snip.Fzf.Source.Reading;
using Snip.Fzf.Source.Walking;

namespace Snip.Fzf;

/// <summary>
/// Chooses where a finder's first candidates come from, as fzf 0.76.0's <c>Reader.ReadSource</c> does (<c>src/reader.go</c>,
/// MIT): standard input when it is not a terminal, else <c>FZF_DEFAULT_COMMAND</c> when it is set and not empty, else the
/// directory walker. A <c>reload</c> bound to <c>start</c> replaces all three inside the finder.
/// </summary>
/// <param name="system">The machine.</param>
/// <param name="options">The parsed options.</param>
internal sealed class FzfFirstCandidates(FzfFinderSystem system, FzfOptions options)
{
    private readonly FzfReadSettings reading = FzfReadSettings.FromOptions(options, system.IsWindows);
    private Task runningCommand = Task.CompletedTask;

    /// <summary>Opens the candidates; nothing is read before the finder reads them.</summary>
    /// <param name="invocation">The run, for its standard input and cancellation.</param>
    /// <returns>The candidates.</returns>
    public async Task<IFzfCandidateSource> OpenAsync(SnipInvocation invocation)
    {
        if (!system.InputIsTerminal(invocation))
        {
            return new FzfStreamCandidates(new FzfStreamSource(FzfTerminalInput.OpenBytes(invocation.Input), reading, system.Clock));
        }

        string? command = system.ReadVariable("FZF_DEFAULT_COMMAND");
        return string.IsNullOrEmpty(command) ? OpenWalker() : await OpenCommandAsync(command, invocation.Cancellation).ConfigureAwait(false);
    }

    /// <summary>Waits until the command has gone; the finder, now ended, has cancelled it.</summary>
    /// <returns>A task that ends when no command runs.</returns>
    public async Task WaitUntilGoneAsync() => await runningCommand.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

    private FzfUpdateCandidates OpenWalker()
    {
        FzfWalkerSource walker = new(FzfWalkerSettings.From(options), reading, system.ReadWalkerSystem(), system.Clock);
        return new FzfUpdateCandidates(walker.Updates, walker.RunAsync);
    }

    private async Task<FzfUpdateCandidates> OpenCommandAsync(string command, CancellationToken cancellationToken)
    {
        FzfShell shell = await FzfShell.Choose(
            system.IsWindows ? FzfPlatform.Windows : FzfPlatform.Unix,
            system.ReadVariable("SHELL"),
            options.InteractiveSettings.GetValueOrDefault("with-shell") ?? string.Empty)
            .WithWindowsProgramPathAsync(system.ProcessRunner, cancellationToken).ConfigureAwait(false);
        FzfCommandSource source = new(system.ProcessRunner, shell, reading, system.Clock);
        source.Start(new FzfSourceCommand(command, []));
        return new FzfUpdateCandidates(source.Updates, stopped => runningCommand = source.RunAsync(stopped));
    }
}
