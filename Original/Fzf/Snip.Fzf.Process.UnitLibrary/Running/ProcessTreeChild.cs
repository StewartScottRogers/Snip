using System.Diagnostics.CodeAnalysis;
using ChildProcess = System.Diagnostics.Process;

namespace Snip.Fzf.Process.Running;

/// <summary>
/// A child in the finder's own process group. Killing it finds its descendants through their parents, so one whose parent has
/// already exited keeps running.
/// </summary>
/// <param name="child">The started process.</param>
[ExcludeFromCodeCoverage(Justification = "A real child process, which a unit test cannot start.")]
internal sealed class ProcessTreeChild(ChildProcess child) : IStartedChild
{
    /// <inheritdoc/>
    public Stream StandardInput => child.StandardInput.BaseStream;

    /// <inheritdoc/>
    public Stream StandardOutput => child.StandardOutput.BaseStream;

    /// <inheritdoc/>
    public Stream StandardError => child.StandardError.BaseStream;

    /// <inheritdoc/>
    public Task WaitForExitAsync(CancellationToken cancellationToken) => child.WaitForExitAsync(cancellationToken);

    /// <inheritdoc/>
    public int ReadExitCode() => child.ExitCode;

    /// <inheritdoc/>
    public void Kill()
    {
        try
        {
            child.Kill(entireProcessTree: true);
        }
        catch (InvalidOperationException)
        {
            // It had already exited.
        }
    }

    /// <inheritdoc/>
    public void Dispose() => child.Dispose();
}
