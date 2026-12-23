using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Snip.Bat.ColourSchemes;

/// <summary>
/// Makes a Windows console act on escape sequences, as bat does before anything else (<c>nu_ansi_term::enable_ansi_support</c>):
/// a console window starts with that off and would show each escape as text. Like bat, it does not set the mode back.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Calls the real console functions, which need a console; ADR-0319 records what was measured.")]
internal static class WindowsConsoleEscapes
{
    /// <summary><c>STD_OUTPUT_HANDLE</c>.</summary>
    public const int StandardOutput = -11;

    /// <summary><c>STD_ERROR_HANDLE</c>.</summary>
    public const int StandardError = -12;

    private const uint ProcessedOutput = 0x0001;
    private const uint VirtualTerminalProcessing = 0x0004;

    /// <summary>Turns escape sequences on. Does nothing when the stream is no console or the console refuses the mode.</summary>
    /// <param name="standardStream">Which standard stream's console.</param>
    public static void Enable(int standardStream)
    {
        nint console = GetStdHandle(standardStream);
        if (GetConsoleMode(console, out uint mode) != 0)
        {
            _ = SetConsoleMode(console, mode | ProcessedOutput | VirtualTerminalProcessing);
        }
    }

    [DllImport("kernel32", ExactSpelling = true)]
    private static extern nint GetStdHandle(int standardHandle);

    [DllImport("kernel32", ExactSpelling = true)]
    private static extern int GetConsoleMode(nint handle, out uint mode);

    [DllImport("kernel32", ExactSpelling = true)]
    private static extern int SetConsoleMode(nint handle, uint mode);
}
