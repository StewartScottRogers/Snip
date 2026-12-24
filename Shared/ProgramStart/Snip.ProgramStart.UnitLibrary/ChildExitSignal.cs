using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Snip.ProgramStart;

/// <summary>
/// The setting of <c>SIGCHLD</c>, the signal a process gets when a program it started ends. A process keeps the setting of the one
/// that started it. Where that one ignores the signal, the system throws away how a program ended, so .NET's <c>Process</c> waits
/// for its end for ever, and <c>waitpid</c> fails (ADR-0417).
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Changes a signal setting of the whole process; ChildExitSignalTests in Snip.Conformance.IntegrationTests run snip with the signal ignored.")]
public static class ChildExitSignal
{
    // From signal.h.
    private const nint DefaultHandler = 0;
    private const nint IgnoringHandler = 1;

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

    [DllImport("libc", EntryPoint = "signal")]
    private static extern nint SetHandler(int signal, nint handler);
}
