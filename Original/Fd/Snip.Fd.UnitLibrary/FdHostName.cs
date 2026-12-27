using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Text;

namespace Snip.Fd;

/// <summary>
/// What fd writes as the host in a <c>--hyperlink</c> address: on Linux and macOS the host's name, through the C library's
/// <c>gethostname</c>; on Windows a slash.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
internal static class FdHostName
{
    // Longer than any system's limit, which is 64 bytes on Linux and 255 on macOS.
    private const int Room = 1024;

    /// <summary>Reads it; a name that cannot be read or is not UTF-8 gives nothing, as in fd.</summary>
    public static string Read()
    {
        if (OperatingSystem.IsWindows())
        {
            return "/";
        }

        byte[] name = new byte[Room];
        if (GetHostName(name, Room - 1) != 0)
        {
            return string.Empty;
        }

        try
        {
            return new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(name, 0, Array.IndexOf(name, (byte)0));
        }
        catch (DecoderFallbackException)
        {
            return string.Empty;
        }
    }

    [DllImport("libc", EntryPoint = "gethostname")]
    private static extern int GetHostName([Out] byte[] name, nuint length);
}
