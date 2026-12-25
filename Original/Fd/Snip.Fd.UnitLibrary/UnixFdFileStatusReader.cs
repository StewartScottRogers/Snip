using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Snip.Fd.Output;

namespace Snip.Fd;

/// <summary>
/// Reads kinds and permission bits on Linux and macOS through the .NET runtime's own <c>stat</c> wrapper, whose
/// <c>FileStatus</c> starts with two 32-bit fields, flags and mode, on each (ADR-0014). The wrapper keeps no link count,
/// so that comes from the C library: <c>statx</c> on Linux, whose layout is the same on every processor, and <c>stat</c> on macOS.
/// </summary>
// Not measured: coverage is measured on Windows only, where this cannot run. UnixFdFileStatusReaderTests run it elsewhere.
[ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
internal sealed class UnixFdFileStatusReader : IFdFileStatusReader
{
    // Every structure read here is at most 256 bytes; the spare room keeps a larger one safe.
    private const int StatusBufferLength = 512;
    private const int ModeOffset = 4;
    private const int FileTypeMask = 0xF000;
    private const int CurrentDirectoryHandle = -100;
    private const uint HardLinkCountMask = 4;
    private const int LinuxHardLinkCountOffset = 16;
    private const int MacHardLinkCountOffset = 6;

    /// <inheritdoc/>
    public FdFileStatus? Read(string path)
    {
        byte[] status = new byte[StatusBufferLength];
        if (Stat(path, status) != 0)
        {
            return null;
        }

        int mode = BitConverter.ToInt32(status, ModeOffset);
        return new FdFileStatus(KindOf(mode & FileTypeMask), mode & ~FileTypeMask);
    }

    /// <inheritdoc/>
    public long ReadHardLinkCount(string path)
    {
        byte[] status = new byte[StatusBufferLength];
        if (OperatingSystem.IsMacOS())
        {
            int result = RuntimeInformation.ProcessArchitecture == Architecture.X64 ? MacX64Stat(path, status) : MacStat(path, status);
            return result == 0 ? BitConverter.ToUInt16(status, MacHardLinkCountOffset) : 1;
        }

        return LinuxStatx(CurrentDirectoryHandle, path, 0, HardLinkCountMask, status) == 0 ? BitConverter.ToUInt32(status, LinuxHardLinkCountOffset) : 1;
    }

    /// <summary>Names the kind of a file type, the bits of <c>st_mode</c> under 0xF000.</summary>
    /// <param name="fileType">The type's bits.</param>
    internal static FdFileKind KindOf(int fileType) => fileType switch
    {
        0x8000 => FdFileKind.File,
        0x4000 => FdFileKind.Directory,
        0x1000 => FdFileKind.Pipe,
        0xA000 => FdFileKind.Link,
        0xC000 => FdFileKind.Socket,
        0x6000 => FdFileKind.BlockDevice,
        0x2000 => FdFileKind.CharacterDevice,
        _ => FdFileKind.Other,
    };

    [DllImport("libSystem.Native", EntryPoint = "SystemNative_Stat")]
    private static extern int Stat([MarshalAs(UnmanagedType.LPUTF8Str)] string path, [Out] byte[] status);

    [DllImport("libc", EntryPoint = "statx")]
    private static extern int LinuxStatx(int directory, [MarshalAs(UnmanagedType.LPUTF8Str)] string path, int flags, uint mask, [Out] byte[] status);

    [DllImport("libc", EntryPoint = "stat")]
    private static extern int MacStat([MarshalAs(UnmanagedType.LPUTF8Str)] string path, [Out] byte[] status);

    [DllImport("libc", EntryPoint = "stat$INODE64")]
    private static extern int MacX64Stat([MarshalAs(UnmanagedType.LPUTF8Str)] string path, [Out] byte[] status);
}
