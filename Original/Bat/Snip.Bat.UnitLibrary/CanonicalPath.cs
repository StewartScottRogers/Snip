using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Snip.Bat;

/// <summary>Finds the one full path a file has once every link in a path is followed, and on Windows with each name in the case
/// it has on disk. It asks the operating system as Rust's <c>fs::canonicalize</c> does; System.IO follows only the last name's link.</summary>
internal static class CanonicalPath
{
    private const int LongestWindowsPath = 32768;
    private const int LongestUnixPath = 4096;

    /// <summary>Finds a file's canonical path.</summary>
    /// <param name="path">A path to a file that can be read.</param>
    /// <returns>The canonical path, or <see langword="null"/> when the system gives none.</returns>
    // Not measured: coverage is measured on Windows only, where the other platforms' arm cannot run. CanonicalPathTests run it elsewhere.
    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    public static string? Of(string path) => OperatingSystem.IsWindows() ? OfWindowsFile(path) : OfUnixFile(path);

    private static string? OfWindowsFile(string path)
    {
        try
        {
            using SafeFileHandle file = File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            char[] canonical = new char[LongestWindowsPath];
            uint length = GetFinalPathNameByHandleW(file, canonical, LongestWindowsPath, 0);
            return length == 0 ? null : new string(canonical, 0, (int)length);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
    private static string? OfUnixFile(string path)
    {
        byte[] canonical = new byte[LongestUnixPath];
        return RealPath(path, canonical) == 0 ? null : System.Text.Encoding.UTF8.GetString(canonical, 0, Array.IndexOf(canonical, (byte)0));
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint GetFinalPathNameByHandleW(SafeFileHandle file, [Out] char[] path, uint length, uint flags);

    [DllImport("libc", EntryPoint = "realpath")]
    private static extern nint RealPath([MarshalAs(UnmanagedType.LPUTF8Str)] string path, [Out] byte[] resolved);
}
