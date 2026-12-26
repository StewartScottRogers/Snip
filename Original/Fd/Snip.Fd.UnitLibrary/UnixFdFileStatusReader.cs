using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Snip.Fd.Output;
using Snip.UnixPaths;

namespace Snip.Fd;

/// <summary>
/// Reads kinds and permission bits on Linux and macOS (<see cref="UnixFdPathStatus"/>). The runtime's <c>stat</c> wrapper keeps no link count,
/// so that comes from the C library: <c>statx</c> on Linux, whose layout is the same on every processor, and <c>stat</c> on macOS.
/// </summary>
// Not measured: coverage is measured on Windows only, where this cannot run. UnixFdFileStatusReaderTests run it elsewhere.
[ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
internal sealed class UnixFdFileStatusReader : IFdFileStatusReader
{
    // Every structure read here is at most 256 bytes; the spare room keeps a larger one safe.
    private const int StatusBufferLength = 512;
    private const int CurrentDirectoryHandle = -100;
    private const uint HardLinkCountMask = 4;
    private const int LinuxHardLinkCountOffset = 16;
    private const int MacHardLinkCountOffset = 6;

    /// <inheritdoc/>
    public FdFileStatus? Read(string path) =>
        UnixFdPathStatus.OfTarget(path) is UnixFdPathStatus status ? new FdFileStatus(status.Kind, status.Mode) : null;

    /// <inheritdoc/>
    public long ReadHardLinkCount(string path)
    {
        byte[] name = PathBytes.NullTerminated(path);
        byte[] status = new byte[StatusBufferLength];
        if (OperatingSystem.IsMacOS())
        {
            int result = RuntimeInformation.ProcessArchitecture == Architecture.X64 ? MacX64Stat(name, status) : MacStat(name, status);
            return result == 0 ? BitConverter.ToUInt16(status, MacHardLinkCountOffset) : 1;
        }

        return LinuxStatx(CurrentDirectoryHandle, name, 0, HardLinkCountMask, status) == 0 ? BitConverter.ToUInt32(status, LinuxHardLinkCountOffset) : 1;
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

    [DllImport("libc", EntryPoint = "statx")]
    private static extern int LinuxStatx(int directory, byte[] path, int flags, uint mask, [Out] byte[] status);

    [DllImport("libc", EntryPoint = "stat")]
    private static extern int MacStat(byte[] path, [Out] byte[] status);

    [DllImport("libc", EntryPoint = "stat$INODE64")]
    private static extern int MacX64Stat(byte[] path, [Out] byte[] status);
}
