using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using ChildProcess = System.Diagnostics.Process;

namespace Snip.Fzf.Process.Running;

/// <summary>
/// A child started with <see cref="ChildProcess"/>, in this process's own group. Killing it finds its descendants through
/// their parents, so one whose parent has exited goes on running.
/// </summary>
/// <param name="child">The started child.</param>
[ExcludeFromCodeCoverage(Justification = "Holds a real child process.")]
internal sealed class ProcessTreeChild(ChildProcess child) : FzfStartedChild
{
    /// <inheritdoc/>
    public override Stream? StandardInput => child.StartInfo.RedirectStandardInput ? child.StandardInput.BaseStream : null;

    /// <inheritdoc/>
    public override Stream? StandardOutput => child.StartInfo.RedirectStandardOutput ? child.StandardOutput.BaseStream : null;

    /// <inheritdoc/>
    public override Stream? StandardError => child.StartInfo.RedirectStandardError ? child.StandardError.BaseStream : null;

    /// <inheritdoc/>
    public override void Kill()
    {
        try
        {
            child.Kill(entireProcessTree: true);
        }
        catch (Exception exception) when (exception is InvalidOperationException or Win32Exception or AggregateException)
        {
            // It had already exited, or some of the tree is not ours to end.
        }
    }

    /// <inheritdoc/>
    public override async Task<int> WaitForExitAsync(CancellationToken cancellationToken)
    {
        await child.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
        return child.ExitCode;
    }

    /// <inheritdoc/>
    public override void Dispose() => child.Dispose();
}
