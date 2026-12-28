using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Snip.ProgramStart;

namespace Snip.Fzf.Process.Running;

/// <summary>
/// A child started on Windows. Killing it does what fzf 0.76.0's <c>KillCommand</c> (<c>src/util/util_windows.go</c>, MIT) does: a child
/// that leads a process group has <c>CTRL_BREAK</c> sent to the group, also when the child has exited; a child that leads none, or a
/// group the event cannot be sent to, is killed alone, and what it started goes on running.
/// </summary>
/// <param name="program">The started program.</param>
/// <param name="leadsOwnGroup">Whether the child was started as the leader of a process group of its own.</param>
[ExcludeFromCodeCoverage(Justification = "Holds a real child process; Snip.Fzf.Process.IntegrationTests run it.")]
internal sealed class SpawnedWindowsChild(SpawnedProgram program, bool leadsOwnGroup) : FzfStartedChild
{
    private const uint CtrlBreakEvent = 1;

    /// <inheritdoc/>
    public override Stream? StandardInput => program.Input;

    /// <inheritdoc/>
    public override Stream? StandardOutput => program.Output;

    /// <inheritdoc/>
    public override Stream? StandardError => program.Error;

    /// <inheritdoc/>
    public override void Kill()
    {
        try
        {
            if (OperatingSystem.IsWindows())
            {
                KillAsFzfDoesOnWindows();
            }
        }
        catch (Exception exception) when (exception is InvalidOperationException or Win32Exception)
        {
            // It had already exited, or it is not ours to end.
        }
    }

    /// <inheritdoc/>
    public override async Task<int> WaitForExitAsync(CancellationToken cancellationToken)
    {
        await program.Running.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
        return program.Running.ExitCode;
    }

    /// <inheritdoc/>
    public override void Dispose() => program.Dispose();

    [SupportedOSPlatform("windows")]
    private void KillAsFzfDoesOnWindows()
    {
        // The handle the running program holds keeps the child's ID from any other process, also once the child has exited. That
        // matters: for an ID that no process has, Windows fails the call and still sends the event to every process of this console.
        if (leadsOwnGroup && GenerateConsoleCtrlEvent(CtrlBreakEvent, (uint)program.Running.ProcessId))
        {
            return;
        }

        program.Running.Kill();
    }

    [DllImport("kernel32", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GenerateConsoleCtrlEvent(uint controlEvent, uint processGroupId);
}
