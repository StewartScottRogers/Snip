namespace Snip.Fzf.Process.Running;

/// <summary>What <c>waitpid</c> says about a process that has ended.</summary>
internal static class UnixWaitStatus
{
    private const int SignalMask = 0x7F;
    private const int SignalledBase = 128;

    /// <summary>Reads the exit code as a shell shows it.</summary>
    /// <param name="status">The status <c>waitpid</c> stored.</param>
    /// <returns>The exit code, or 128 and the signal's number when a signal ended the process.</returns>
    public static int ExitCode(int status)
    {
        int signal = status & SignalMask;
        return signal == 0 ? (status >> 8) & 0xFF : SignalledBase + signal;
    }
}
