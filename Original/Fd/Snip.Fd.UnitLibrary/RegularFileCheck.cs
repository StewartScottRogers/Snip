using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Snip.Walk;

namespace Snip.Fd;

/// <summary>
/// Tells a regular file from a named pipe, a socket or a device, whose reader could wait for ever or never come to an end.
/// <see cref="File.Exists(string)"/> answers yes for all of them.
/// </summary>
internal static class RegularFileCheck
{
    /// <summary>Whether <paramref name="path"/> leads to a regular file once links are followed. Nothing is read from it.</summary>
    /// <param name="path">A full path.</param>
    /// <returns><see langword="true"/> for a regular file; <see langword="false"/> for anything else, or for nothing.</returns>
    public static bool LeadsToRegularFile(string path) => File.Exists(path) && IsDiskFile(path);

    // Not measured: coverage is measured on Windows only, where the other platforms' arm cannot run.
    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    private static bool IsDiskFile(string path) => OperatingSystem.IsWindows() ? IsWindowsDiskFile(path) : UnixFileType.IsRegular(path);

    // Windows has a volume and file index to give for a file on a disk only.
    private static bool IsWindowsDiskFile(string path)
    {
        try
        {
            _ = new DiskWalkFileSystem().Follow(Path.GetFullPath(path));
            return true;
        }
        catch (IOException)
        {
            return false;
        }
    }

    /// <summary>
    /// Reads a file's type on Linux and macOS through the .NET runtime's own <c>stat</c> wrapper, whose <c>FileStatus</c>
    /// starts with two 32-bit fields, flags and mode, on each (ADR-0014).
    /// </summary>
    // Not measured: coverage is measured on Windows only, where this cannot run.
    [ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
    private static class UnixFileType
    {
        // FileStatus is under 200 bytes in every .NET release; the spare room keeps a larger one safe.
        private const int StatusBufferLength = 512;
        private const int ModeOffset = 4;
        private const int FileTypeMask = 0xF000;
        private const int RegularFile = 0x8000;

        public static bool IsRegular(string path)
        {
            byte[] status = new byte[StatusBufferLength];
            return Stat(path, status) == 0 && (BitConverter.ToInt32(status, ModeOffset) & FileTypeMask) == RegularFile;
        }

        [DllImport("libSystem.Native", EntryPoint = "SystemNative_Stat")]
        private static extern int Stat([MarshalAs(UnmanagedType.LPUTF8Str)] string path, [Out] byte[] status);
    }
}
