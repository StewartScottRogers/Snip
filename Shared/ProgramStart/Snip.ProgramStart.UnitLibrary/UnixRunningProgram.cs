using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Snip.ProgramStart;

/// <summary>
/// A program <see cref="UnixSpawn"/> started. A thread waits for it and takes its end from the system, which keeps no zombie then, also
/// when nobody else waits. It is only killed while its end is not taken: until then its ID belongs to no other process.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Waits for and kills a real process; Snip.ProgramStart.IntegrationTests run it.")]
internal sealed class UnixRunningProgram : RunningProgram
{
    private const int InterruptedCall = 4;
    private const int SignalMask = 0x7F;
    private const int SignalledExitCode = 128;

    // From sys/wait.h; the same on Linux and macOS, except WNOWAIT.
    private const int OneProcess = 1;
    private const int Exited = 4;

    // Larger than siginfo_t, which is 128 bytes on Linux and 104 on macOS.
    private const int SignalInformationSize = 256;

    private readonly Lock gate = new();
    private readonly int processId;
    private readonly TaskCompletionSource<int> ended = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private bool isReaped;

    /// <summary>Starts to wait for a child of this process.</summary>
    /// <param name="processId">Its ID.</param>
    public UnixRunningProgram(int processId)
    {
        this.processId = processId;
        new Thread(Await) { IsBackground = true }.Start();
    }

    private static int LeaveUnreaped => OperatingSystem.IsLinux() ? 0x01000000 : 0x20;

    /// <inheritdoc/>
    public override int ExitCode => ended.Task.IsCompleted
        ? ended.Task.Result
        : throw new InvalidOperationException("The program has not ended.");

    /// <inheritdoc/>
    public override void WaitForExit() => ended.Task.Wait();

    /// <inheritdoc/>
    public override Task WaitForExitAsync(CancellationToken cancellationToken) => ended.Task.WaitAsync(cancellationToken);

    /// <inheritdoc/>
    public override int ProcessId => processId;

    /// <inheritdoc/>
    public override void Kill() => Kill(entireProcessTree: false);

    /// <inheritdoc/>
    public override void KillTree() => Kill(entireProcessTree: true);

    private void Kill(bool entireProcessTree)
    {
        lock (gate)
        {
            if (isReaped)
            {
                return;
            }

            try
            {
                using Process process = Process.GetProcessById(processId);
                process.Kill(entireProcessTree);
            }
            catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or Win32Exception or AggregateException)
            {
                // It had already ended, or some of the tree is not ours to end.
            }
        }
    }

    // A process that ignores SIGCHLD has no end to take, which the ports refuse a start for (ADR-0480); the code is then -1.
    private void Await()
    {
        byte[] information = new byte[SignalInformationSize];
        while (WaitForState(OneProcess, processId, information, Exited | LeaveUnreaped) < 0 && Marshal.GetLastPInvokeError() == InterruptedCall)
        {
        }

        int exitCode;
        lock (gate)
        {
            int result;
            int status;
            do
            {
                result = WaitForProcess(processId, out status, 0);
            }
            while (result < 0 && Marshal.GetLastPInvokeError() == InterruptedCall);

            isReaped = true;
            int signal = status & SignalMask;
            exitCode = result != processId ? -1
                : signal == 0 ? (status >> 8) & 0xFF
                : SignalledExitCode + signal;
        }

        ended.SetResult(exitCode);
    }

    [DllImport("libc", EntryPoint = "waitid", SetLastError = true)]
    private static extern int WaitForState(int idType, int id, byte[] information, int options);

    [DllImport("libc", EntryPoint = "waitpid", SetLastError = true)]
    private static extern int WaitForProcess(int processId, out int status, int options);
}
