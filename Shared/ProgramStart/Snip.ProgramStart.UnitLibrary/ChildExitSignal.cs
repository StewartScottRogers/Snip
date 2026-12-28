using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Snip.ProgramStart;

/// <summary>
/// The setting of <c>SIGCHLD</c>, the signal a process gets when a program it started ends. A process keeps the setting of the one
/// that started it. Where that one ignores the signal, the system throws away how a program ended, so .NET's <c>Process</c> waits
/// for its end for ever, and <c>waitpid</c> fails (ADR-0417, ADR-0480).
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Reads and changes a signal setting of the whole process; ChildExitSignalTests in Snip.Conformance.IntegrationTests run snip with the signal ignored, and ProcessCommandLauncherIgnoredChildExitSignalTests in Snip.Fd.Exec.IntegrationTests ignores it around a refused start.")]
public static class ChildExitSignal
{
    // From signal.h.
    private const nint DefaultHandler = 0;
    private const nint IgnoringHandler = 1;

    // Larger than struct sigaction (152 bytes with glibc, 16 on macOS).
    private const int SignalActionSize = 512;

    private static int Number => OperatingSystem.IsMacOS() ? 20 : 17;

    /// <summary>
    /// Off Windows, gives <c>SIGCHLD</c> its default setting back when this process was started with it ignored. Only for the first
    /// line of an executable of Snip's own: in a caller's process the setting is the caller's, and .NET has its own handler there
    /// once it has started a program.
    /// </summary>
    public static void StopIgnoring()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        nint previous = SetHandler(Number, DefaultHandler);
        if (previous is not (DefaultHandler or IgnoringHandler))
        {
            _ = SetHandler(Number, previous);
        }
    }

    /// <summary>
    /// Asked before a program is started whose end is waited for: the system throws the end away, and .NET's <c>Process</c> waits for ever, while this process
    /// ignores <c>SIGCHLD</c>, which only a caller of the .NET API can (ADR-0480). Reads the setting and leaves it as it is.
    /// </summary>
    /// <param name="program">The program that would be started.</param>
    /// <returns>Why it must not be started, or <see langword="null"/> when its end can be waited for.</returns>
    public static string? FindWaitRefusal(string program) =>
        IsIgnored() ? $"cannot run '{program}': this process ignores SIGCHLD, so the end of the program could not be seen" : null;

    private static bool IsIgnored()
    {
        if (OperatingSystem.IsWindows())
        {
            return false;
        }

        // The handler comes first in struct sigaction with glibc, musl and macOS alike.
        byte[] current = new byte[SignalActionSize];
        return ReadAction(Number, 0, current) == 0 && MemoryMarshal.Read<nint>(current) == IgnoringHandler;
    }

    [DllImport("libc", EntryPoint = "signal")]
    private static extern nint SetHandler(int signal, nint handler);

    // With no new action, sigaction only reads.
    [DllImport("libc", EntryPoint = "sigaction")]
    private static extern int ReadAction(int signal, nint newAction, [Out] byte[] currentAction);
}
