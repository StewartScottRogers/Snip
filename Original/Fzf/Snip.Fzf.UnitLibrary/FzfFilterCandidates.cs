using System.Buffers;
using System.IO.Pipelines;
using Snip.Command.Abstractions;
using Snip.Fzf.Finder.Execution;
using Snip.Fzf.Options;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Process.Running;
using Snip.Fzf.Source.Commands;
using Snip.Fzf.Source.Walking;

namespace Snip.Fzf;

/// <summary>
/// Hands everything <c>-f</c> filters to the filter while it arrives. As fzf 0.76.0's <c>Run</c> and <c>Reader.ReadSource</c> do
/// (<c>src/core.go</c> and <c>src/reader.go</c>, MIT), it comes from the last <c>reload</c> or <c>reload-sync</c> bound to <c>start</c>;
/// else from standard input when that is not a terminal; else from <c>FZF_DEFAULT_COMMAND</c> when it is set and not empty; else from the
/// directory walker.
/// </summary>
/// <param name="system">The machine.</param>
/// <param name="options">The parsed options.</param>
/// <param name="filter">Reads and filters the candidates. It is called once.</param>
internal sealed class FzfFilterCandidates(FzfFinderSystem system, FzfOptions options, FzfFilterCandidates.Filter filter)
{
    /// <summary>Reads the candidates to their end and prints the matches.</summary>
    /// <param name="candidates">The candidates, one after the other. A read gives what has arrived.</param>
    /// <param name="endWithNul">Whether each candidate ends with NUL; otherwise with a newline.</param>
    /// <param name="cancellationToken">Stops it.</param>
    /// <returns>The exit code.</returns>
    public delegate Task<int> Filter(Stream candidates, bool endWithNul, CancellationToken cancellationToken);

    /// <summary>Filters the candidates. Standard input is left unread when they come from somewhere else.</summary>
    /// <param name="invocation">
    /// The run, for its standard input and cancellation. A running command is killed when the run is cancelled and when the filter fails, as
    /// it does once the program reading its output has gone.
    /// </param>
    /// <returns>The filter's exit code.</returns>
    public async Task<int> FilterAsync(SnipInvocation invocation)
    {
        if (FzfStartReload.TakeFrom(FzfBindings.From(options)).Command is string reload)
        {
            return await FilterCommandAsync(reload, invocation.Cancellation).ConfigureAwait(false);
        }

        if (!system.InputIsTerminal(invocation))
        {
            return await filter(FzfTerminalInput.OpenBytes(invocation.Input), options.Read0, invocation.Cancellation).ConfigureAwait(false);
        }

        string? command = system.ReadVariable("FZF_DEFAULT_COMMAND");
        return string.IsNullOrEmpty(command)
            ? await FilterWalkAsync(system.CreateWalker(options), invocation.Cancellation).ConfigureAwait(false)
            : await FilterCommandAsync(command, invocation.Cancellation).ConfigureAwait(false);
    }

    // With -f fzf hands the shell the command as written, replacing no placeholder and setting no FZF_* variable. A command that fails
    // or cannot start says nothing: what it printed is filtered.
    private async Task<int> FilterCommandAsync(string command, CancellationToken cancellationToken)
    {
        FzfShell shell = await system.ChooseShellAsync(options, cancellationToken).ConfigureAwait(false);
        using CancellationTokenSource stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Task<int>? filtering = null;
        FzfProcessRequest request = new(shell.CommandLineFor(command, ownProcessGroup: true))
        {
            StandardOutput = FzfOutputMode.Stream,
            StandardOutputReader = (output, _) => filtering = FilterOrStopAsync(output, options.Read0, stop),
            StandardError = FzfOutputMode.Discard,
        };
        Task running = system.ProcessRunner.RunAsync(request, stop.Token);
        await running.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

        // When the filter failed, that is why the command was stopped, and what to report. A command that never started has no output.
        int exitCode = await (filtering ?? filter(Stream.Null, options.Read0, cancellationToken)).ConfigureAwait(false);
        await running.ConfigureAwait(false);
        return exitCode;
    }

    // NUL is the one character no path holds, so a path with a newline in it stays one candidate, as in fzf.
    private async Task<int> FilterWalkAsync(FzfWalkerSource walker, CancellationToken cancellationToken)
    {
        using CancellationTokenSource stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Pipe paths = new();
        Task walking = Task.WhenAll(walker.RunAsync(stop.Token), WritePathsAsync(walker, paths.Writer, stop.Token));
        Task<int> filtering = FilterOrStopAsync(paths.Reader.AsStream(), endWithNul: true, stop);
        await walking.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        int exitCode = await filtering.ConfigureAwait(false);
        await walking.ConfigureAwait(false);
        return exitCode;
    }

    private static async Task WritePathsAsync(FzfWalkerSource walker, PipeWriter paths, CancellationToken cancellationToken)
    {
        Exception? failure = null;
        try
        {
            await foreach (FzfCandidateUpdate update in walker.Updates.ReadAllAsync(cancellationToken).ConfigureAwait(false))
            {
                foreach (byte[] path in update.Chunks.SelectMany(chunk => chunk))
                {
                    paths.Write<byte>([.. path, 0]);
                }

                await paths.FlushAsync(cancellationToken).ConfigureAwait(false);
            }

            // A cancelled walk ends as a finished one does.
            cancellationToken.ThrowIfCancellationRequested();
        }
        catch (Exception exception)
        {
            failure = exception;
        }

        await paths.CompleteAsync(failure).ConfigureAwait(false);
    }

    private async Task<int> FilterOrStopAsync(Stream candidates, bool endWithNul, CancellationTokenSource stop)
    {
        Task<int> filtering = filter(candidates, endWithNul, stop.Token);
        await ((Task)filtering).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        if (!filtering.IsCompletedSuccessfully)
        {
            await stop.CancelAsync().ConfigureAwait(false);
        }

        return await filtering.ConfigureAwait(false);
    }
}
