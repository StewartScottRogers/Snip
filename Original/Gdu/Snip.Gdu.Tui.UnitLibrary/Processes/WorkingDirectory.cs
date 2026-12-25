using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Snip.Gdu.Scanner;
using Snip.UnixPaths;

namespace Snip.Gdu.Tui.Processes;

/// <summary>Moves this process to a directory, as Go's <c>os.Chdir</c>.</summary>
[ExcludeFromCodeCoverage(Justification = "Moves the whole process, which would disturb the tests that run at the same time.")]
internal static class WorkingDirectory
{
    /// <summary>Moves to a directory by its exact name: one that is not UTF-8 too, which <c>System.IO</c> would take for another (ADR-0297).</summary>
    /// <param name="path">The directory's absolute path.</param>
    /// <exception cref="IOException">It cannot; the message is Go's.</exception>
    public static void MoveTo(string path)
    {
        // A relative path, which only an imported export gives, would lead below whatever directory was listed before.
        if (!AbsolutePath.Is(path, OperatingSystem.IsWindows()))
        {
            throw new IOException($"chdir {path}: not an absolute path");
        }

        bool hasMoved = OperatingSystem.IsWindows() ? SetCurrentDirectory(path) : ChangeDirectory(PathBytes.NullTerminated(path)) == 0;
        if (!hasMoved)
        {
            throw new IOException($"chdir {path}: {GoSystemError.Text(Marshal.GetLastPInvokeError())}");
        }
    }

    [DllImport("kernel32", EntryPoint = "SetCurrentDirectoryW", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetCurrentDirectory(string path);

    [DllImport("libSystem.Native", EntryPoint = "SystemNative_ChDir", SetLastError = true)]
    private static extern int ChangeDirectory(byte[] path);
}
