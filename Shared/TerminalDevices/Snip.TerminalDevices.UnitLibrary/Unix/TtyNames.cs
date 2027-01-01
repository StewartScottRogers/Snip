using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Text;

namespace Snip.TerminalDevices.Unix;

/// <summary>What the C library says of terminals.</summary>
[ExcludeFromCodeCoverage(Justification = "Asks the real operating system about real terminals; UnixTtyChoiceTests pass fakes.")]
internal static class TtyNames
{
    private const int StandardErrorDescriptor = 2;
    private const int LongestName = 4096;

    /// <summary>The device of the terminal standard error is on, or null when it is on none.</summary>
    public static string? OfStandardError()
    {
        byte[] name = new byte[LongestName];
        return TtyName(StandardErrorDescriptor, name, name.Length) == 0
            ? Encoding.UTF8.GetString(name, 0, Array.IndexOf(name, (byte)0))
            : null;
    }

    /// <summary>Whether the path can be opened and is a terminal.</summary>
    public static bool IsTerminal(string path)
    {
        try
        {
            using FileStream stream = new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, bufferSize: 0);
            return IsATty((int)stream.SafeFileHandle.DangerousGetHandle()) == 1;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return false;
        }
    }

    [DllImport("libc", EntryPoint = "ttyname_r")]
    private static extern int TtyName(int descriptor, [In, Out] byte[] name, nint length);

    [DllImport("libc", EntryPoint = "isatty")]
    private static extern int IsATty(int descriptor);
}
