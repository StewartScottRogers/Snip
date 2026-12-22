using Snip.Fzf.Process.Running;
using Snip.SideEffects;

namespace Snip.Fzf.Finder.Loop;

/// <summary>
/// Refuses every command while this process's <see cref="SideEffectGate"/> is closed, as in the MCP server (ADR-0187), and
/// otherwise runs it with <paramref name="processes"/>.
/// </summary>
/// <param name="processes">What runs the commands.</param>
internal sealed class FzfGatedProcesses(IFzfProcessRunner processes) : IFzfProcessRunner
{
    /// <inheritdoc/>
    public Task<FzfProcessResult> RunAsync(FzfProcessRequest request, CancellationToken cancellationToken)
    {
        SideEffectGate.ForThisProcess.ThrowIfProgramRefused(request.CommandLine.Program);
        return processes.RunAsync(request, cancellationToken);
    }
}