using Snip.Fzf.Actions.Display;
using Snip.Fzf.Actions.Selection;
using Snip.Fzf.Finder.Output;

namespace Snip.Fzf.Finder.Loop;

/// <summary>How the finder ends: the first request to end it, and what it then does once the terminal is restored.</summary>
/// <param name="output">Prints the selection.</param>
internal sealed class FzfFinderEnding(FzfSelectionWriter output) : IFzfExitRequests, IFzfPrintQueue
{
    private readonly List<string> queuedLines = [];
    private Func<CancellationToken, ValueTask<int>>? finish;
    private bool isAborted;

    /// <summary>Gets a value indicating whether something ended the finder.</summary>
    public bool IsRequested => finish is not null;

    /// <summary>Gets a value indicating whether the finder ended without being aborted: it printed the selection or the query, had nothing to print, or runs a <c>become</c> command.</summary>
    public bool IsCompleted => IsRequested && !isAborted;

    /// <inheritdoc/>
    public void Add(string line) => queuedLines.Add(line);

    /// <inheritdoc/>
    public void RequestExit(FzfExitRequest request)
    {
        isAborted |= !IsRequested && request.Kind == FzfExitKind.Aborted;
        RequestEnd(async cancellationToken =>
        {
            await output.WriteAsync(request, queuedLines, cancellationToken);
            return request.ExitCode;
        });
    }

    /// <summary>Ends the finder with something other than printing the selection, such as the command of <c>become</c>. Only the first request counts.</summary>
    /// <param name="end">Runs once the terminal is restored and gives the exit code.</param>
    public void RequestEnd(Func<CancellationToken, ValueTask<int>> end) => finish ??= end;

    /// <summary>Does what the request asked for.</summary>
    /// <returns>The exit code.</returns>
    public ValueTask<int> FinishAsync() => finish!(CancellationToken.None);
}
