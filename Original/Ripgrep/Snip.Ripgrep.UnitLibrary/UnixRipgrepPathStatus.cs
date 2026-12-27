using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Snip.UnixPaths;

namespace Snip.Ripgrep;

/// <summary>
/// What Linux and macOS record of a file, read by its path's bytes through the .NET runtime's own <c>stat</c> and <c>lstat</c> wrappers,
/// whose <c>FileStatus</c> is laid out the same on each (ADR-0014, ADR-0473).
/// </summary>
/// <param name="Mode">Its type and permission bits.</param>
/// <param name="AccessTime">When it was last read, in UTC.</param>
/// <param name="LastWriteTime">When it was last modified, in UTC.</param>
/// <param name="BirthTime">When it was made, in UTC; <see cref="LastWriteTime"/> where the file system does not tell.</param>
/// <param name="Device">The number of the file system it is on.</param>
/// <param name="Inode">Its number there.</param>
// Not measured: coverage is measured on Windows only, where this cannot run. The differential tests on Linux run it.
[ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
internal readonly record struct UnixRipgrepPathStatus(int Mode, DateTime AccessTime, DateTime LastWriteTime, DateTime BirthTime, ulong Device, ulong Inode)
{
    // FileStatus is under 200 bytes in every .NET release; the spare room keeps a larger one safe.
    private const int BufferLength = 512;
    private const int TypeMask = 0xF000;
    private const int DirectoryType = 0x4000;
    private const int RegularFileType = 0x8000;
    private const int LinkType = 0xA000;
    private const int AnyExecute = 0x49;
    private const int HasBirthTime = 1;

    /// <summary>Gets a value indicating whether it is a directory.</summary>
    public bool IsDirectory => (Mode & TypeMask) == DirectoryType;

    /// <summary>Gets a value indicating whether it is a regular file.</summary>
    public bool IsRegularFile => (Mode & TypeMask) == RegularFileType;

    /// <summary>Gets a value indicating whether it is a symbolic link.</summary>
    public bool IsLink => (Mode & TypeMask) == LinkType;

    /// <summary>Gets a value indicating whether somebody may execute it.</summary>
    public bool IsExecutable => (Mode & AnyExecute) != 0;

    /// <summary>Reads what is at a path, which may be a link.</summary>
    /// <param name="path">The path, as <see cref="PathBytes"/> reads it.</param>
    /// <returns>The status, or <see langword="null"/> when it cannot be read.</returns>
    public static UnixRipgrepPathStatus? OfEntry(string path) => Read(LStat, path, out _);

    /// <summary>Reads what a path leads to once every link is followed.</summary>
    /// <param name="path">The path, as <see cref="PathBytes"/> reads it.</param>
    /// <returns>The status, or <see langword="null"/> when it cannot be read.</returns>
    public static UnixRipgrepPathStatus? OfTarget(string path) => Read(Stat, path, out _);

    /// <inheritdoc cref="OfEntry(string)"/>
    /// <exception cref="IOException">The system refuses; <see cref="Exception.HResult"/> holds its <c>errno</c>.</exception>
    public static UnixRipgrepPathStatus OfEntryOrThrow(string path) => Read(LStat, path, out int error) ?? throw FailureOf(error);

    /// <inheritdoc cref="OfTarget(string)"/>
    /// <exception cref="IOException">The system refuses; <see cref="Exception.HResult"/> holds its <c>errno</c>.</exception>
    public static UnixRipgrepPathStatus OfTargetOrThrow(string path) => Read(Stat, path, out int error) ?? throw FailureOf(error);

    private static UnixRipgrepPathStatus? Read(Func<byte[], byte[], int> ask, string path, out int error)
    {
        byte[] status = new byte[BufferLength];
        if (path.Contains('\0', StringComparison.Ordinal) || ask(PathBytes.NullTerminated(path), status) != 0)
        {
            error = Marshal.GetLastPInvokeError();
            return null;
        }

        error = 0;
        DateTime written = TimeAt(status, 40);
        return new UnixRipgrepPathStatus(
            BitConverter.ToInt32(status, 4),
            TimeAt(status, 24),
            written,
            (BitConverter.ToInt32(status, 0) & HasBirthTime) != 0 ? TimeAt(status, 72) : written,
            BitConverter.ToUInt64(status, 88),
            BitConverter.ToUInt64(status, 104));
    }

    // Seconds and nanoseconds, one after the other.
    private static DateTime TimeAt(byte[] status, int offset) =>
        DateTime.UnixEpoch.AddSeconds(BitConverter.ToInt64(status, offset)).AddTicks(BitConverter.ToInt64(status, offset + 8) / TimeSpan.NanosecondsPerTick);

    private static IOException FailureOf(int error) => new(Marshal.GetPInvokeErrorMessage(error), error);

    [DllImport("libSystem.Native", EntryPoint = "SystemNative_Stat", SetLastError = true)]
    private static extern int Stat(byte[] path, [Out] byte[] status);

    [DllImport("libSystem.Native", EntryPoint = "SystemNative_LStat", SetLastError = true)]
    private static extern int LStat(byte[] path, [Out] byte[] status);
}
