namespace Snip.Gdu.Scanner.Unix;

/// <summary>The fields gdu reads from an entry's <c>lstat</c> on Linux and macOS.</summary>
/// <param name="Device">The device the entry lives on (<c>st_dev</c>).</param>
/// <param name="Inode">The entry's inode number (<c>st_ino</c>).</param>
/// <param name="LinkCount">How many hard links the entry has (<c>st_nlink</c>).</param>
/// <param name="Size">The entry's size in bytes (<c>st_size</c>).</param>
/// <param name="AllocatedBlocks">The 512-byte blocks allocated to it (<c>st_blocks</c>).</param>
internal readonly record struct UnixFileStatus(ulong Device, ulong Inode, long LinkCount, long Size, long AllocatedBlocks)
{
    private const uint FileTypeMask = 0xF000;
    private const uint RegularFileType = 0x8000;
    private const uint DirectoryType = 0x4000;
    private const uint SymbolicLinkType = 0xA000;
    private const uint SocketType = 0xC000;
    private const uint PipeType = 0x1000;
    private const uint CharacterDeviceType = 0x2000;
    private const uint BlockDeviceType = 0x6000;
    private const uint CompressedFlag = 0x20;
    private const int TicksPerSecond = (int)TimeSpan.TicksPerSecond;
    private const int NanosecondsPerTick = 100;

    private static readonly long EarliestSecond = DateTimeOffset.MinValue.ToUnixTimeSeconds();
    private static readonly long LatestSecond = DateTimeOffset.MaxValue.ToUnixTimeSeconds();

    /// <summary>The unit <c>st_blocks</c> counts in on Linux and macOS.</summary>
    public const long BlockUnit = 512;

    /// <summary>Gets the entry's type and permissions (<c>st_mode</c>).</summary>
    public uint Mode { get; init; }

    /// <summary>Gets macOS's file flags (<c>st_flags</c>), 0 on Linux.</summary>
    public uint Flags { get; init; }

    /// <summary>Gets the seconds of its last modification time (<c>st_mtim.tv_sec</c>), from the start of 1970.</summary>
    public long ModificationSeconds { get; init; }

    /// <summary>Gets the nanoseconds after <see cref="ModificationSeconds"/> (<c>st_mtim.tv_nsec</c>).</summary>
    public long ModificationNanoseconds { get; init; }

    /// <summary>Gets its last modification time; a file system can hold any number, so one outside the years 1 to 9999 is the nearest time in them.</summary>
    public DateTimeOffset ModificationTime => DateTimeOffset
        .FromUnixTimeSeconds(Math.Clamp(ModificationSeconds, EarliestSecond, LatestSecond))
        .AddTicks(Math.Clamp(ModificationNanoseconds / NanosecondsPerTick, 0, TicksPerSecond - 1));

    /// <summary>Gets a value indicating whether it is a regular file: no directory, link, pipe, socket or device.</summary>
    public bool IsRegularFile => (Mode & FileTypeMask) == RegularFileType;

    /// <summary>Gets a value indicating whether it is a named pipe, socket or device.</summary>
    public bool IsPipeSocketOrDevice => (Mode & FileTypeMask) is PipeType or SocketType or CharacterDeviceType or BlockDeviceType;

    /// <summary>Gets a value indicating whether macOS keeps the file compressed (<c>UF_COMPRESSED</c>).</summary>
    public bool IsCompressed => (Flags & CompressedFlag) != 0;

    /// <summary>Gets the bytes the entry occupies on disk, as gdu reports it: allocated blocks times 512.</summary>
    public long DiskUsage => AllocatedBlocks * BlockUnit;

    /// <summary>Tells what gdu takes an entry for: a pipe or a device is a file to it, and a socket is not.</summary>
    /// <param name="mode">The entry's <c>st_mode</c>, or its type's bits alone.</param>
    /// <returns>The kind.</returns>
    public static ScanEntryKind KindOf(uint mode) => (mode & FileTypeMask) switch
    {
        DirectoryType => ScanEntryKind.Directory,
        SymbolicLinkType => ScanEntryKind.SymbolicLink,
        SocketType => ScanEntryKind.Other,
        _ => ScanEntryKind.RegularFile,
    };
}
