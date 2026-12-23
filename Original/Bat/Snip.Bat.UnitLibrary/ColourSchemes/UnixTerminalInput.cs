using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Snip.Bat.ColourSchemes;

/// <summary>Counts and adds to the input waiting in the real Unix terminal, with <c>ioctl</c> requests.</summary>
[ExcludeFromCodeCoverage(Justification = "Calls the real terminal driver, which needs a terminal.")]
internal static class UnixTerminalInput
{
    // FIONREAD and TIOCSTI, on Linux and on macOS.
    private const nuint LinuxCountUnread = 0x541B;
    private const nuint MacOSCountUnread = 0x4004667F;
    private const nuint LinuxSimulateInput = 0x5412;
    private const nuint MacOSSimulateInput = 0x80017472;

    /// <summary>Counts the bytes waiting to be read.</summary>
    /// <returns>The number; 0 when the terminal does not say.</returns>
    public static int CountUnread()
    {
        using SafeFileHandle terminal = Open();
        int count = 0;
        return Request(terminal, LinuxCountUnread, MacOSCountUnread, ref count) ? count : 0;
    }

    /// <summary>
    /// Adds each byte to the terminal's input. The terminal treats it as typed: it echoes it, and Ctrl+C interrupts. A Linux
    /// kernel may refuse (<c>dev.tty.legacy_tiocsti=0</c>, since 6.2), and then the input is lost.
    /// </summary>
    /// <param name="typed">The bytes.</param>
    public static void Type(byte[] typed)
    {
        try
        {
            using SafeFileHandle terminal = Open();
            foreach (int key in typed)
            {
                int argument = key; // The request reads one byte: the low one, which comes first.
                if (!Request(terminal, LinuxSimulateInput, MacOSSimulateInput, ref argument))
                {
                    return;
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The terminal has gone.
        }
    }

    private static SafeFileHandle Open() => File.OpenHandle("/dev/tty", FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite);

    // ioctl's third argument is variadic. Apple's ARM64 convention passes those on the stack, after the registers the unused arguments fill.
    private static bool Request(SafeFileHandle terminal, nuint linuxRequest, nuint macOSRequest, ref int argument) =>
        !OperatingSystem.IsMacOS() ? IoControl(terminal, linuxRequest, ref argument) == 0
        : RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? IoControlOnStack(terminal, macOSRequest, 0, 0, 0, 0, 0, 0, ref argument) == 0
        : IoControl(terminal, macOSRequest, ref argument) == 0;

    [DllImport("libc", EntryPoint = "ioctl", ExactSpelling = true)]
    private static extern int IoControl(SafeFileHandle descriptor, nuint request, ref int argument);

    [DllImport("libc", EntryPoint = "ioctl", ExactSpelling = true)]
    private static extern int IoControlOnStack(SafeFileHandle descriptor, nuint request, nint unused2, nint unused3, nint unused4, nint unused5, nint unused6, nint unused7, ref int argument);
}
