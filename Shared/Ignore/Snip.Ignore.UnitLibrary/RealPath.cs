using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace Snip.Ignore;

/// <summary>
/// Finds the one path of a directory in which every link is followed and, on Windows, each name has the letter case it has on disk. It asks
/// the operating system as Rust's <c>fs::canonicalize</c> does, so a loop of links or a share that does not answer ends as it does for fd and rg.
/// </summary>
internal static class RealPath
{
    private const int LongestPlainWindowsPath = 247;
    private const int LongestWindowsPath = 32768;
    private const int LongestUnixPath = 4096;
    private const uint ShareReadWriteDelete = 7;
    private const uint OpenExisting = 3;
    private const uint BackupSemantics = 0x02000000;

    /// <summary>Finds the real path of a directory or file.</summary>
    /// <param name="path">A full path.</param>
    /// <returns>The real path, on Windows behind <c>\\?\</c>; <see langword="null"/> when the system gives none.</returns>
    // Not measured: coverage is measured on Windows only, where the other platforms' arm cannot run.
    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    public static string? Of(string path) => OperatingSystem.IsWindows() ? OnWindows(path) : OnUnix(path);

    /// <summary>The path in the form that Windows does not limit to 260 characters, when it is long enough to need it.</summary>
    internal static string WithoutLengthLimit(string path)
    {
        if (path.Length <= LongestPlainWindowsPath || path.StartsWith(@"\\?\", StringComparison.Ordinal))
        {
            return path;
        }

        return path.StartsWith(@"\\", StringComparison.Ordinal) ? @"\\?\UNC\" + path[2..] : @"\\?\" + path;
    }

    private static string? OnWindows(string path)
    {
        // No access is asked for, so a directory that may not be listed has a real path too. Directories need BackupSemantics.
        using SafeFileHandle handle = CreateFileW(WithoutLengthLimit(path), 0, ShareReadWriteDelete, 0, OpenExisting, BackupSemantics, 0);
        if (handle.IsInvalid)
        {
            return null;
        }

        char[] real = new char[LongestWindowsPath];
        int length = (int)GetFinalPathNameByHandleW(handle, real, LongestWindowsPath, 0);
        return length == 0 ? null : new string(real, 0, length);
    }

    [ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
    private static string? OnUnix(string path)
    {
        byte[] real = new byte[LongestUnixPath];
        return ResolvePath(path, real) == 0 ? null : Encoding.UTF8.GetString(real, 0, Array.IndexOf(real, (byte)0));
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern SafeFileHandle CreateFileW(string path, uint access, uint share, nint security, uint disposition, uint flags, nint template);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint GetFinalPathNameByHandleW(SafeFileHandle file, [Out] char[] path, uint length, uint flags);

    [DllImport("libc", EntryPoint = "realpath")]
    private static extern nint ResolvePath([MarshalAs(UnmanagedType.LPUTF8Str)] string path, [Out] byte[] resolved);
}
