using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Snip.Gdu;

/// <summary>
/// Makes the Windows console on standard output act on escape sequences, as gdu's colour library (fatih/color) does: a console
/// window starts with that off and would show each escape as text. Like gdu, it does not set the mode back.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Calls the real console functions, which need a console; ADR-0294 records what was measured.")]
internal static class WindowsConsoleEscapes
{
    private const int StandardOutput = -11;
    private const uint ProcessedOutput = 0x0001;
    private const uint VirtualTerminalProcessing = 0x0004;

    /// <summary>Turns escape sequences on. Does nothing off Windows, or when standard output is no console or refuses the mode.</summary>
    public static void Enable()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        nint output = GetStdHandle(StandardOutput);
        if (GetConsoleMode(output, out uint mode) != 0)
        {
            _ = SetConsoleMode(output, mode | ProcessedOutput | VirtualTerminalProcessing);
        }
    }

    [DllImport("kernel32", ExactSpelling = true)]
    private static extern nint GetStdHandle(int standardHandle);

    [DllImport("kernel32", ExactSpelling = true)]
    private static extern int GetConsoleMode(nint handle, out uint mode);

    [DllImport("kernel32", ExactSpelling = true)]
    private static extern int SetConsoleMode(nint handle, uint mode);
}
