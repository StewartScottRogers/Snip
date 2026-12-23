using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Snip.Gdu.Tui.Processes;

namespace Snip.Gdu.Tui.Actions.Launching;

/// <summary>Job control by <c>SIGTSTP</c> and <c>SIGCONT</c>, as gdu's <c>stopProcess</c>.</summary>
[ExcludeFromCodeCoverage(Justification = "Stops the real process.")]
internal sealed class PosixJobControl : IJobControl
{
    private const int LinuxTerminalStop = 20;
    private const int BsdTerminalStop = 18;

    // The system ignores SIGTSTP when no shell is there to continue the process. gdu then waits for ever.
    private static readonly TimeSpan LongestWaitWhenNotStopped = TimeSpan.FromSeconds(1);

    /// <inheritdoc/>
    public string? Stop()
    {
        if (OperatingSystem.IsWindows())
        {
            return null;
        }

        using ManualResetEventSlim continued = new();
        using PosixSignalRegistration watch = PosixSignalRegistration.Create(PosixSignal.SIGCONT, _ => continued.Set());
        if (Kill(Environment.ProcessId, OperatingSystem.IsLinux() ? LinuxTerminalStop : BsdTerminalStop) != 0)
        {
            return GoSystemError.Text(Marshal.GetLastPInvokeError());
        }

        // The stop may reach this thread a moment after the call returns, when the terminal must still be given back.
        continued.Wait(LongestWaitWhenNotStopped);
        return null;
    }

    [DllImport("libc", EntryPoint = "kill", SetLastError = true)]
    private static extern int Kill(int process, int signal);
}
