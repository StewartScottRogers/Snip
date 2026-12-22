using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Snip.Fzf.Finder.Suspend;

/// <summary>Job control by <c>SIGTSTP</c> and <c>SIGCONT</c>, as fzf 0.76.0's <c>src/terminal_unix.go</c> (MIT) does it. On Windows, which has none, it does nothing.</summary>
[ExcludeFromCodeCoverage(Justification = "Sends the real SIGTSTP, which stops the process, and registers for the real SIGCONT; FzfSuspendPartTests use a fake.")]
internal sealed class PosixJobControl : IFzfJobControl
{
    private const int CallersProcessGroup = 0;
    private const int LinuxTerminalStop = 20;
    private const int BsdTerminalStop = 18;

    /// <inheritdoc/>
    public void Stop()
    {
        if (!OperatingSystem.IsWindows())
        {
            _ = Kill(CallersProcessGroup, OperatingSystem.IsLinux() ? LinuxTerminalStop : BsdTerminalStop);
        }
    }

    /// <inheritdoc/>
    public IDisposable WatchContinue(Action onContinued) => OperatingSystem.IsWindows()
        ? new CancellationTokenSource()
        : PosixSignalRegistration.Create(PosixSignal.SIGCONT, _ => onContinued());

    [DllImport("libc", EntryPoint = "kill")]
    private static extern int Kill(int processOrGroup, int signal);
}
