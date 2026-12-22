using Snip.Fzf.Process.Running;

namespace Snip.Fzf.Source.Commands;

/// <summary>Answers each request with the next of <paramref name="acts"/>, for children a <c>ScriptedProcessRunner</c> cannot play.</summary>
internal sealed class ActingProcessRunner(params Func<FzfProcessRequest, CancellationToken, Task<FzfProcessResult>>[] acts) : IFzfProcessRunner
{
    private int started;

    /// <summary>A child that prints what a test delivers to <paramref name="output"/> and exits when it ends.</summary>
    public static Func<FzfProcessRequest, CancellationToken, Task<FzfProcessResult>> Printing(Stream output, int exitCode = 0) =>
        async (request, cancellationToken) =>
        {
            await request.StandardOutputReader!(output, cancellationToken);
            return FzfProcessResult.Exited(exitCode);
        };

    public Task<FzfProcessResult> RunAsync(FzfProcessRequest request, CancellationToken cancellationToken) =>
        acts[Interlocked.Increment(ref started) - 1](request, cancellationToken);
}
