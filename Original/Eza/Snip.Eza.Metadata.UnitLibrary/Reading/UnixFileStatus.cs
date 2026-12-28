using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Snip.UnixPaths;

namespace Snip.Eza.Metadata.Reading;

/// <summary>
/// Reads <c>lstat</c>, or <c>stat</c> for a link's target, on Linux and macOS. Mode, owners, size, times, inode and device
/// come from the .NET runtime's own shims, <c>SystemNative_LStat</c> and <c>SystemNative_Stat</c>, whose <c>FileStatus</c> layout is the same everywhere (ADR-0014). The shim keeps no
/// link count or block count, so those come from the C library's own <c>lstat</c>, whose <c>struct stat</c> layout is
/// known here for Linux on x64 and Arm64 and for macOS; elsewhere they stay null (ADR-0064). A path goes to both by its
/// bytes (<see cref="PathBytes"/>).
/// </summary>
// Not measured: coverage is measured on Windows only, where this cannot run. ReadingTests run it on Linux and macOS.
[ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
internal static class UnixFileStatus
{
    private const int HasBirthTimeFlag = 1;
    private const int StatBufferLength = 512;
    private const int FileTypeMask = 0xF000;
    private const int DirectoryType = 0x4000;

    /// <summary>Reads <paramref name="path"/> without following a final link.</summary>
    /// <exception cref="IOException">The system refuses; <see cref="Exception.HResult"/> holds its <c>errno</c>.</exception>
    public static UnixRawStatus Read(string path) => Read(path, followLink: false);

    /// <summary>Reads what <paramref name="path"/> finally leads to, through any links.</summary>
    /// <exception cref="IOException">The system refuses; <see cref="Exception.HResult"/> holds its <c>errno</c>.</exception>
    public static UnixRawStatus ReadTarget(string path) => Read(path, followLink: true);

    /// <summary>Returns whether <paramref name="path"/> leads to a directory, through any links.</summary>
    public static bool LeadsToDirectory(string path) =>
        ShimStat(PathBytes.NullTerminated(path), out FileStatus status) == 0 && (status.Mode & FileTypeMask) == DirectoryType;

    private static UnixRawStatus Read(string path, bool followLink)
    {
        byte[] bytes = PathBytes.NullTerminated(path);
        int result = followLink ? ShimStat(bytes, out FileStatus status) : ShimLStat(bytes, out status);
        if (result != 0)
        {
            // Read first: looking up the message replaces the saved error.
            int error = Marshal.GetLastPInvokeError();
            throw new IOException($"{Marshal.GetPInvokeErrorMessage(error)} : '{path}'", error);
        }

        (long? links, long? blocks) = ReadLinksAndBlocks(bytes, followLink);
        return new UnixRawStatus(status.Mode, status.UserId, status.GroupId, status.Size, status.Inode, status.DeviceNumber)
        {
            Modified = UnixTimestamp.ToTime(status.ModifiedSeconds, status.ModifiedNanoseconds),
            Accessed = UnixTimestamp.ToTime(status.AccessedSeconds, status.AccessedNanoseconds),
            Changed = UnixTimestamp.ToTime(status.ChangedSeconds, status.ChangedNanoseconds),
            // The runtime fills a birth time on macOS only; Linux has it from statx alone.
            Created = (status.Flags & HasBirthTimeFlag) != 0 ? UnixTimestamp.ToTime(status.BirthSeconds, status.BirthNanoseconds)
                : OperatingSystem.IsLinux() ? LinuxBirthTime.Read(bytes, followLink)
                : null,
            LinkCount = links,
            Blocks = blocks,
        };
    }

    private static (long? Links, long? Blocks) ReadLinksAndBlocks(byte[] path, bool followLink)
    {
        byte[] stat = new byte[StatBufferLength];
        if (OperatingSystem.IsMacOS())
        {
            return CLibraryStatus(path, stat, followLink) == 0 ? (BitConverter.ToUInt16(stat, 6), BitConverter.ToInt64(stat, 104)) : (null, null);
        }

        return RuntimeInformation.ProcessArchitecture switch
        {
            Architecture.X64 when CLibraryStatus(path, stat, followLink) == 0 => ((long)BitConverter.ToUInt64(stat, 16), BitConverter.ToInt64(stat, 64)),
            Architecture.Arm64 when CLibraryStatus(path, stat, followLink) == 0 => (BitConverter.ToUInt32(stat, 20), BitConverter.ToInt64(stat, 64)),
            _ => (null, null),
        };
    }

    private static int CLibraryStatus(byte[] path, byte[] stat, bool followLink)
    {
        if (OperatingSystem.IsMacOS() && RuntimeInformation.ProcessArchitecture == Architecture.X64)
        {
            return followLink ? MacX64Stat(path, stat) : MacX64LStat(path, stat);
        }

        return followLink ? LibcStat(path, stat) : LibcLStat(path, stat);
    }

    [DllImport("libSystem.Native", EntryPoint = "SystemNative_Stat", SetLastError = true)]
    private static extern int ShimStat(byte[] path, out FileStatus status);

    [DllImport("libSystem.Native", EntryPoint = "SystemNative_LStat", SetLastError = true)]
    private static extern int ShimLStat(byte[] path, out FileStatus status);

    [DllImport("libc", EntryPoint = "lstat")]
    private static extern int LibcLStat(byte[] path, [Out] byte[] stat);

    [DllImport("libc", EntryPoint = "lstat$INODE64")]
    private static extern int MacX64LStat(byte[] path, [Out] byte[] stat);

    [DllImport("libc", EntryPoint = "stat")]
    private static extern int LibcStat(byte[] path, [Out] byte[] stat);

    [DllImport("libc", EntryPoint = "stat$INODE64")]
    private static extern int MacX64Stat(byte[] path, [Out] byte[] stat);

    /// <summary>The runtime's <c>FileStatus</c>, with room to spare after it.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 256)]
    private struct FileStatus
    {
        [FieldOffset(0)]
        public int Flags;

        [FieldOffset(4)]
        public int Mode;

        [FieldOffset(8)]
        public uint UserId;

        [FieldOffset(12)]
        public uint GroupId;

        [FieldOffset(16)]
        public long Size;

        [FieldOffset(24)]
        public long AccessedSeconds;

        [FieldOffset(32)]
        public long AccessedNanoseconds;

        [FieldOffset(40)]
        public long ModifiedSeconds;

        [FieldOffset(48)]
        public long ModifiedNanoseconds;

        [FieldOffset(56)]
        public long ChangedSeconds;

        [FieldOffset(64)]
        public long ChangedNanoseconds;

        [FieldOffset(72)]
        public long BirthSeconds;

        [FieldOffset(80)]
        public long BirthNanoseconds;

        [FieldOffset(96)]
        public ulong DeviceNumber;

        [FieldOffset(104)]
        public ulong Inode;
    }
}
