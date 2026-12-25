using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Snip.StandardStreams;

/// <summary>
/// Makes a Windows console act on escape sequences: a console window starts with that off and shows each escape as text. The mode is
/// not set back, as no upstream does (ADR-0450).
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Calls the real console functions, which need a console; WindowsConsoleColourTests runs snip in one.")]
public static class WindowsConsoleEscapes
{
    private const int StandardOutput = -11;
    private const int StandardError = -12;
    private const uint ProcessedOutput = 0x0001;
    private const uint VirtualTerminalProcessing = 0x0004;

    /// <summary>Turns escape sequences on for the console of standard output. Does nothing off Windows, when that is no console, or when the console refuses.</summary>
    public static void EnableOnOutput() => Enable(StandardOutput);

    /// <summary>Turns escape sequences on for the console of standard error. Does nothing off Windows, when that is no console, or when the console refuses.</summary>
    public static void EnableOnError() => Enable(StandardError);

    private static void Enable(int standardHandle)
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        using SafeFileHandle console = new(GetStdHandle(standardHandle), ownsHandle: false);
        if (WindowsConsoleMode.TryRead(console, out uint mode))
        {
            _ = WindowsConsoleMode.TrySet(console, mode | ProcessedOutput | VirtualTerminalProcessing);
        }
    }

    [DllImport("kernel32", ExactSpelling = true)]
    private static extern nint GetStdHandle(int standardHandle);
}
