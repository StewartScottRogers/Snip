using System.Text;
using Snip.Command.Abstractions;
using Snip.Fzf.Finder.Execution;
using Snip.Fzf.Options;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Process.Running;
using Snip.Fzf.Source.Commands;
using Snip.Fzf.Source.Walking;

namespace Snip.Fzf;

/// <summary>
/// Everything <c>-f</c> filters, read to its end. As fzf 0.76.0's <c>Run</c> and <c>Reader.ReadSource</c> do (<c>src/core.go</c> and
/// <c>src/reader.go</c>, MIT), it comes from the last <c>reload</c> or <c>reload-sync</c> bound to <c>start</c>; else from standard input
/// when that is not a terminal; else from <c>FZF_DEFAULT_COMMAND</c> when it is set and not empty; else from the directory walker.
/// </summary>
/// <param name="Bytes">The candidates, one after the other.</param>
/// <param name="EndWithNul">Whether each candidate ends with NUL; otherwise with a newline.</param>
internal sealed record FzfFilterCandidates(MemoryStream Bytes, bool EndWithNul)
{
    /// <summary>Reads the candidates. Standard input is left unread when they come from somewhere else.</summary>
    /// <param name="system">The machine.</param>
    /// <param name="options">The parsed options.</param>
    /// <param name="invocation">The run, for its standard input and cancellation, which kills a running command.</param>
    /// <returns>The candidates.</returns>
    public static async Task<FzfFilterCandidates> ReadAsync(FzfFinderSystem system, FzfOptions options, SnipInvocation invocation)
    {
        if (FzfStartReload.TakeFrom(FzfBindings.From(options)).Command is string reload)
        {
            return await ReadCommandAsync(system, options, reload, invocation.Cancellation).ConfigureAwait(false);
        }

        if (!system.InputIsTerminal(invocation))
        {
            string text = await invocation.Input.ReadToEndAsync(invocation.Cancellation).ConfigureAwait(false);
            return new FzfFilterCandidates(new MemoryStream(Encoding.UTF8.GetBytes(text)), options.Read0);
        }

        string? command = system.ReadVariable("FZF_DEFAULT_COMMAND");
        return string.IsNullOrEmpty(command)
            ? await WalkAsync(system.CreateWalker(options), invocation.Cancellation).ConfigureAwait(false)
            : await ReadCommandAsync(system, options, command, invocation.Cancellation).ConfigureAwait(false);
    }

    // With -f fzf hands the shell the command as written, replacing no placeholder and setting no FZF_* variable. A command that fails
    // or cannot start says nothing: what it printed is filtered.
    private static async Task<FzfFilterCandidates> ReadCommandAsync(FzfFinderSystem system, FzfOptions options, string command, CancellationToken cancellationToken)
    {
        FzfShell shell = await system.ChooseShellAsync(options, cancellationToken).ConfigureAwait(false);
        FzfProcessRequest request = new(shell.CommandLineFor(command, ownProcessGroup: true)) { StandardError = FzfOutputMode.Discard };
        FzfProcessResult result = await system.ProcessRunner.RunAsync(request, cancellationToken).ConfigureAwait(false);
        return new FzfFilterCandidates(new MemoryStream(result.StandardOutput.ToArray()), options.Read0);
    }

    // NUL is the one character no path holds, so a path with a newline in it stays one candidate, as in fzf.
    private static async Task<FzfFilterCandidates> WalkAsync(FzfWalkerSource walker, CancellationToken cancellationToken)
    {
        await walker.RunAsync(cancellationToken).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        MemoryStream paths = new();
        await foreach (FzfCandidateUpdate update in walker.Updates.ReadAllAsync(cancellationToken).ConfigureAwait(false))
        {
            foreach (byte[] path in update.Chunks.SelectMany(chunk => chunk))
            {
                paths.Write(path);
                paths.WriteByte(0);
            }
        }

        paths.Position = 0;
        return new FzfFilterCandidates(paths, EndWithNul: true);
    }
}
