using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Snip.Eza.Metadata.Reading;

/// <summary>
/// Reads <c>lstat</c> on Linux and macOS. Mode, owners, size, times, inode and device come from the .NET runtime's own
/// shim, <c>SystemNative_LStat</c>, whose <c>FileStatus</c> layout is the same everywhere (ADR-0014). The shim keeps no
/// link count or block count, so those come from the C library's own <c>lstat</c>, whose <c>struct stat</c> layout is
/// known here for Linux on x64 and Arm64 and for macOS; elsewhere they stay null (ADR-0062).
/// </summary>
// Not measured: coverage is measured on Windows only, where this cannot run. ReadingTests run it on Linux and macOS.
[ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
internal static class UnixFileStatus
{
    private const int HasBirthTimeFlag = 1;
    private const int StatBufferLength = 512;

    /// <summary>Reads <paramref name="path"/> without following a final link.</summary>
    /// <exception cref="IOException">The system refuses; <see cref="Exception.HResult"/> holds its <c>errno</c>.</exception>
    public static UnixRawStatus Read(string path)
    {
        if (ShimLStat(path, out FileStatus status) != 0)
        {
            // Read first: looking up the message replaces the saved error.
            int error = Marshal.GetLastPInvokeError();
            throw new IOException($"{Marshal.GetPInvokeErrorMessage(error)} : '{path}'", error);
        }

        (long? links, long? blocks) = ReadLinksAndBlocks(path);
        return new UnixRawStatus(status.Mode, status.UserId, status.GroupId, status.Size, status.Inode, status.DeviceNumber)
        {
            Modified = Time(status.ModifiedSeconds, status.ModifiedNanoseconds),
            Accessed = Time(status.AccessedSeconds, status.AccessedNanoseconds),
            Changed = Time(status.ChangedSeconds, status.ChangedNanoseconds),
            Created = (status.Flags & HasBirthTimeFlag) != 0 ? Time(status.BirthSeconds, status.BirthNanoseconds) : null,
            LinkCount = links,
            Blocks = blocks,
        };
    }

    private static DateTimeOffset Time(long seconds, long nanoseconds) =>
        DateTimeOffset.FromUnixTimeSeconds(seconds).AddTicks(nanoseconds / 100);

    private static (long? Links, long? Blocks) ReadLinksAndBlocks(string path)
    {
        byte[] stat = new byte[StatBufferLength];
        if (OperatingSystem.IsMacOS())
        {
            int result = RuntimeInformation.ProcessArchitecture == Architecture.X64 ? MacX64LStat(path, stat) : LibcLStat(path, stat);
            return result == 0 ? (BitConverter.ToUInt16(stat, 6), BitConverter.ToInt64(stat, 104)) : (null, null);
        }

        return RuntimeInformation.ProcessArchitecture switch
        {
            Architecture.X64 when LibcLStat(path, stat) == 0 => ((long)BitConverter.ToUInt64(stat, 16), BitConverter.ToInt64(stat, 64)),
            Architecture.Arm64 when LibcLStat(path, stat) == 0 => (BitConverter.ToUInt32(stat, 20), BitConverter.ToInt64(stat, 64)),
            _ => (null, null),
        };
    }

    [DllImport("libSystem.Native", EntryPoint = "SystemNative_LStat", SetLastError = true)]
    private static extern int ShimLStat([MarshalAs(UnmanagedType.LPUTF8Str)] string path, out FileStatus status);

    [DllImport("libc", EntryPoint = "lstat")]
    private static extern int LibcLStat([MarshalAs(UnmanagedType.LPUTF8Str)] string path, [Out] byte[] stat);

    [DllImport("libc", EntryPoint = "lstat$INODE64")]
    private static extern int MacX64LStat([MarshalAs(UnmanagedType.LPUTF8Str)] string path, [Out] byte[] stat);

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
