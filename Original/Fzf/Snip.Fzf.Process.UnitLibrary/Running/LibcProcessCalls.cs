using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Snip.Fzf.Process.Running;

/// <summary><see cref="IUnixProcessCalls"/> by the C library of Linux and macOS.</summary>
[ExcludeFromCodeCoverage(Justification = "Waits for and kills real processes; UnixProcessGroupTests use a fake and Snip.Fzf.Process.IntegrationTests run this one.")]
internal sealed class LibcProcessCalls : IUnixProcessCalls
{
    private const int InterruptedCall = 4;
    private const int KillSignal = 9;
    private const int SignalMask = 0x7F;
    private const int SignalledExitCode = 128;

    // From sys/wait.h; the same on Linux and macOS, except WNOWAIT.
    private const int OneProcess = 1;
    private const int DoNotBlock = 1;
    private const int Exited = 4;

    // Larger than siginfo_t, which is 128 bytes on Linux and 104 on macOS.
    private const int SignalInformationSize = 256;

    private static int LeaveUnreaped => OperatingSystem.IsLinux() ? 0x01000000 : 0x20;

    /// <inheritdoc/>
    public int OwnProcessGroup() => GetProcessGroup();

    /// <inheritdoc/>
    public bool IsChild(int processId) => WaitWithoutReaping(processId, DoNotBlock);

    /// <inheritdoc/>
    public void WaitForExit(int processId) => _ = WaitWithoutReaping(processId, 0);

    /// <inheritdoc/>
    public int? Reap(int processId)
    {
        int result;
        int status;
        do
        {
            result = WaitForProcess(processId, out status, DoNotBlock);
        }
        while (result < 0 && Marshal.GetLastPInvokeError() == InterruptedCall);

        int signal = status & SignalMask;
        return result != processId ? null
            : signal == 0 ? (status >> 8) & 0xFF
            : SignalledExitCode + signal;
    }

    /// <inheritdoc/>
    public void KillGroup(int processGroup) => _ = Kill(-processGroup, KillSignal);

    private static bool WaitWithoutReaping(int processId, int options)
    {
        byte[] information = new byte[SignalInformationSize];
        int result;
        do
        {
            result = WaitForState(OneProcess, processId, information, Exited | LeaveUnreaped | options);
        }
        while (result < 0 && Marshal.GetLastPInvokeError() == InterruptedCall);

        return result == 0;
    }

    [DllImport("libc", EntryPoint = "getpgrp")]
    private static extern int GetProcessGroup();

    [DllImport("libc", EntryPoint = "kill")]
    private static extern int Kill(int processOrGroup, int signal);

    [DllImport("libc", EntryPoint = "waitid", SetLastError = true)]
    private static extern int WaitForState(int idType, int id, byte[] information, int options);

    [DllImport("libc", EntryPoint = "waitpid", SetLastError = true)]
    private static extern int WaitForProcess(int processId, out int status, int options);
}
