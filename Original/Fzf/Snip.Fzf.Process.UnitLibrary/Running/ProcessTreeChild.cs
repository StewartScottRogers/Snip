using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using ChildProcess = System.Diagnostics.Process;

namespace Snip.Fzf.Process.Running;

/// <summary>
/// A child started with <see cref="ChildProcess"/>. Killing it does on Windows what fzf 0.76.0's <c>KillCommand</c>
/// (<c>src/util/util_windows.go</c>, MIT) does: a child that leads a process group has <c>CTRL_BREAK</c> sent to the group, also
/// when the child has exited; a child that leads none, or a group the event cannot be sent to, is killed alone, and what it
/// started goes on running. On Linux and macOS, where such a child is in this process's own group, killing it finds its
/// descendants through their parents, so one whose parent has exited goes on running.
/// </summary>
/// <param name="child">The started child.</param>
/// <param name="leadsOwnGroup">Whether the child was started as the leader of a process group of its own, which only Windows asks of this class.</param>
[ExcludeFromCodeCoverage(Justification = "Holds a real child process.")]
internal sealed class ProcessTreeChild(ChildProcess child, bool leadsOwnGroup) : FzfStartedChild
{
    private const uint CtrlBreakEvent = 1;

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
            if (OperatingSystem.IsWindows())
            {
                KillAsFzfDoesOnWindows();
            }
            else
            {
                child.Kill(entireProcessTree: true);
            }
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

    [SupportedOSPlatform("windows")]
    private void KillAsFzfDoesOnWindows()
    {
        // The open handle keeps the child's ID from any other process, also once the child has exited. That matters:
        // for an ID that no process has, Windows fails the call and still sends the event to every process of this console.
        if (leadsOwnGroup && !child.SafeHandle.IsInvalid && GenerateConsoleCtrlEvent(CtrlBreakEvent, (uint)child.Id))
        {
            return;
        }

        child.Kill();
    }

    [DllImport("kernel32", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GenerateConsoleCtrlEvent(uint controlEvent, uint processGroupId);
}
