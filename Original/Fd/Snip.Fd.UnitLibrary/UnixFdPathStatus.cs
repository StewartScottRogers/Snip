using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Snip.Fd.Output;
using Snip.UnixPaths;

namespace Snip.Fd;

/// <summary>
/// What Linux and macOS record of a file, read by its path's bytes through the .NET runtime's own <c>stat</c> and <c>lstat</c> wrappers,
/// whose <c>FileStatus</c> is laid out the same on each (ADR-0014, ADR-0454).
/// </summary>
/// <param name="Kind">What kind of file it is.</param>
/// <param name="Mode">Its permission bits, set-user-ID, set-group-ID and sticky included.</param>
/// <param name="UserId">The user who owns it.</param>
/// <param name="GroupId">The group that owns it.</param>
/// <param name="Length">Its length in bytes; a link's is that of the path it holds.</param>
/// <param name="LastWriteTime">When it was last modified, in UTC.</param>
/// <param name="Device">The number of the file system it is on.</param>
/// <param name="Inode">Its number there.</param>
// Not measured: coverage is measured on Windows only, where this cannot run. FdNameBytesTests run it elsewhere.
[ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
internal readonly record struct UnixFdPathStatus(
    FdFileKind Kind, int Mode, uint UserId, uint GroupId, long Length, DateTime LastWriteTime, ulong Device, ulong Inode)
{
    // FileStatus is under 200 bytes in every .NET release; the spare room keeps a larger one safe.
    private const int BufferLength = 512;
    private const int FileTypeMask = 0xF000;
    private const int NanosecondsPerTick = 100;

    /// <summary>Reads what is at a path, which may be a link.</summary>
    /// <param name="path">The path, as <see cref="PathBytes"/> reads it.</param>
    /// <returns>The status, or <see langword="null"/> when it cannot be read.</returns>
    public static UnixFdPathStatus? OfEntry(string path) => Read(LStat, path, out _);

    /// <summary>Reads what a path leads to once every link is followed.</summary>
    /// <param name="path">The path, as <see cref="PathBytes"/> reads it.</param>
    /// <returns>The status, or <see langword="null"/> when it cannot be read.</returns>
    public static UnixFdPathStatus? OfTarget(string path) => Read(Stat, path, out _);

    /// <inheritdoc cref="OfEntry(string)"/>
    /// <exception cref="IOException">The system refuses; <see cref="Exception.HResult"/> holds its <c>errno</c>.</exception>
    public static UnixFdPathStatus OfEntryOrThrow(string path) => Read(LStat, path, out int error) ?? throw FailureOf(error);

    /// <inheritdoc cref="OfTarget(string)"/>
    /// <exception cref="IOException">The system refuses; <see cref="Exception.HResult"/> holds its <c>errno</c>.</exception>
    public static UnixFdPathStatus OfTargetOrThrow(string path) => Read(Stat, path, out int error) ?? throw FailureOf(error);

    private static UnixFdPathStatus? Read(Func<byte[], byte[], int> ask, string path, out int error)
    {
        byte[] status = new byte[BufferLength];
        if (path.Contains('\0', StringComparison.Ordinal) || ask(PathBytes.NullTerminated(path), status) != 0)
        {
            error = Marshal.GetLastPInvokeError();
            return null;
        }

        error = 0;
        int mode = BitConverter.ToInt32(status, 4);
        return new UnixFdPathStatus(
            UnixFdFileStatusReader.KindOf(mode & FileTypeMask),
            mode & ~FileTypeMask,
            BitConverter.ToUInt32(status, 8),
            BitConverter.ToUInt32(status, 12),
            BitConverter.ToInt64(status, 16),
            DateTime.UnixEpoch.AddSeconds(BitConverter.ToInt64(status, 40)).AddTicks(BitConverter.ToInt64(status, 48) / NanosecondsPerTick),
            BitConverter.ToUInt64(status, 88),
            BitConverter.ToUInt64(status, 104));
    }

    private static IOException FailureOf(int error) => new(Marshal.GetPInvokeErrorMessage(error), error);

    [DllImport("libSystem.Native", EntryPoint = "SystemNative_Stat", SetLastError = true)]
    private static extern int Stat(byte[] path, [Out] byte[] status);

    [DllImport("libSystem.Native", EntryPoint = "SystemNative_LStat", SetLastError = true)]
    private static extern int LStat(byte[] path, [Out] byte[] status);
}
