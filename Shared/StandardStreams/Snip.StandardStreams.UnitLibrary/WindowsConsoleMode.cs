using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Snip.StandardStreams;

/// <summary>The mode of a Windows console's input or screen, through kernel32. Nothing else in Snip calls these functions (ADR-0450).</summary>
[ExcludeFromCodeCoverage(Justification = "Calls the real console functions, which need a console; WindowsConsoleColourTests runs snip in one.")]
public static class WindowsConsoleMode
{
    /// <summary>Reads the mode.</summary>
    /// <param name="console">A handle, of a console or not.</param>
    /// <param name="mode">The mode's flags.</param>
    /// <returns><see langword="false"/> when the handle is no console's; <see cref="Marshal.GetLastPInvokeError"/> then tells why.</returns>
    public static bool TryRead(SafeFileHandle console, out uint mode) => GetConsoleMode(console, out mode) != 0;

    /// <summary>Sets the mode, which stays when the process ends.</summary>
    /// <param name="console">The console's handle.</param>
    /// <param name="mode">The mode's flags.</param>
    /// <returns><see langword="false"/> when the console refuses, as one older than Windows 10 does a flag it does not know.</returns>
    public static bool TrySet(SafeFileHandle console, uint mode) => SetConsoleMode(console, mode) != 0;

    [DllImport("kernel32", ExactSpelling = true, SetLastError = true)]
    private static extern int GetConsoleMode(SafeFileHandle handle, out uint mode);

    [DllImport("kernel32", ExactSpelling = true, SetLastError = true)]
    private static extern int SetConsoleMode(SafeFileHandle handle, uint mode);
}
