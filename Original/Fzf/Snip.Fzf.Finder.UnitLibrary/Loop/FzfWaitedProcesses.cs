using Snip.Fzf.Process.Running;

namespace Snip.Fzf.Finder.Loop;

/// <summary>
/// Runs the commands the finder waits for (<c>execute</c>, <c>execute-silent</c>, <c>transform</c>, <c>--info-command</c>) and
/// tells whether one is running, as fzf 0.76.0's <c>executing</c> does (<c>src/terminal.go</c>, MIT).
/// </summary>
/// <param name="processes">What runs them.</param>
internal sealed class FzfWaitedProcesses(IFzfProcessRunner processes) : IFzfProcessRunner
{
    private int running;

    /// <summary>Gets a value indicating whether a command is running; read from any thread.</summary>
    public bool IsRunning => Volatile.Read(ref running) > 0;

    /// <inheritdoc/>
    public async Task<FzfProcessResult> RunAsync(FzfProcessRequest request, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref running);
        try
        {
            return await processes.RunAsync(request, cancellationToken);
        }
        finally
        {
            Interlocked.Decrement(ref running);
        }
    }
}
