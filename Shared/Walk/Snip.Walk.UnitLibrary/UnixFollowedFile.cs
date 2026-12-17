using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Snip.Walk;

/// <summary>
/// Reads a <see cref="FollowedFile"/> on Linux and macOS through the .NET runtime's own <c>stat</c> wrapper, whose
/// layout is the same on every Unix and processor (ADR-0012).
/// </summary>
// Not measured: coverage is measured on Windows only, where this cannot run. DiskWalkFileSystemTests run it elsewhere.
[ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
internal static class UnixFollowedFile
{
    private const int FileTypeMask = 0xF000;
    private const int DirectoryType = 0x4000;

    /// <summary>Reads what <paramref name="path"/> is, following links.</summary>
    /// <exception cref="IOException">The system refuses; <see cref="Exception.HResult"/> holds its <c>errno</c>.</exception>
    public static FollowedFile Read(string path)
    {
        if (Stat(path, out FileStatus status) != 0)
        {
            // Read first: looking up the message replaces the saved error.
            int error = Marshal.GetLastPInvokeError();
            throw new IOException($"{Marshal.GetPInvokeErrorMessage(error)} : '{path}'", error);
        }

        bool isDirectory = (status.Mode & FileTypeMask) == DirectoryType;
        return new FollowedFile(new FileIdentity(status.Device, status.Inode), isDirectory ? FileAttributes.Directory : FileAttributes.Normal);
    }

    [DllImport("libSystem.Native", EntryPoint = "SystemNative_Stat", SetLastError = true)]
    private static extern int Stat([MarshalAs(UnmanagedType.LPUTF8Str)] string path, out FileStatus status);

    /// <summary>The fields used here of the runtime's <c>FileStatus</c>, with room to spare after them.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 256)]
    private struct FileStatus
    {
        [FieldOffset(4)]
        public int Mode;

        [FieldOffset(88)]
        public ulong Device;

        [FieldOffset(104)]
        public ulong Inode;
    }
}
