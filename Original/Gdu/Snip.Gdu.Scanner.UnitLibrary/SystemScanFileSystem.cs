using System.Text;
using Snip.Gdu.Scanner.Unix;
using Snip.Gdu.Scanner.Windows;

namespace Snip.Gdu.Scanner;

/// <summary>The scan's file-system seam on the real disk, through <c>System.IO</c> and, on Linux and macOS, <c>lstat</c>.</summary>
/// <remarks>
/// On Linux and macOS this machine's scan reads each entry's <c>lstat</c> (ADR-0142), as gdu does: disk usage is the
/// allocated blocks times 512, and the device, inode and link count let a file with several hard links count once.
/// Without <c>lstat</c> (the <see cref="SystemScanFileSystem(bool)"/> constructor, or a C library or processor it
/// does not know) disk usage off Windows is the apparent size rounded up to whole 4096-byte blocks, a directory's own
/// disk usage is taken as 4096 bytes, and no hard link is detected. On Windows gdu itself reports disk usage equal to
/// the apparent size and a directory's own disk usage as 0 bytes, which this matches. A directory's own apparent size is
/// 0 everywhere: gdu 6.0.0 adds up only its children's apparent sizes (measured on Windows and Linux).
/// </remarks>
public sealed class SystemScanFileSystem : IScanFileSystem
{
    private readonly IUnixFileStatusReader? _statusReader;

    /// <summary>The block size disk usage is rounded up to on Linux and macOS.</summary>
    public const long UnixBlockSize = 4096;

    private static readonly EnumerationOptions ListEverything = new()
    {
        AttributesToSkip = 0,
        IgnoreInaccessible = false,
        RecurseSubdirectories = false,
        ReturnSpecialDirectories = false,
    };

    /// <summary>
    /// Initializes a new instance of the <see cref="SystemScanFileSystem"/> class for this machine's platform, reading
    /// <c>lstat</c> on Linux and macOS.
    /// </summary>
    public SystemScanFileSystem()
        : this(OperatingSystem.IsWindows(), LibcFileStatusReader.ForThisMachine())
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SystemScanFileSystem"/> class that reads through <c>System.IO</c> alone.</summary>
    /// <param name="windows">Whether sizes and errors follow gdu on Windows or on Linux and macOS.</param>
    public SystemScanFileSystem(bool windows)
        : this(windows, statusReader: null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SystemScanFileSystem"/> class.</summary>
    /// <param name="windows">Whether sizes and errors follow gdu on Windows or on Linux and macOS.</param>
    /// <param name="statusReader">Reads each entry's <c>lstat</c>, or <see langword="null"/> to approximate without it.</param>
    internal SystemScanFileSystem(bool windows, IUnixFileStatusReader? statusReader)
    {
        IsWindows = windows;
        _statusReader = statusReader;
    }

    /// <inheritdoc/>
    public bool IsWindows { get; }

    /// <inheritdoc/>
    public char DirectorySeparator => Path.DirectorySeparatorChar;

    /// <inheritdoc/>
    /// <remarks>The empty path is the current directory, as Go's <c>filepath.Abs</c> has it.</remarks>
    public string GetFullPath(string path) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path.Length == 0 ? "." : path));

    /// <inheritdoc/>
    public ScanEntry? GetEntry(string fullPath)
    {
        FileSystemInfo info = new FileInfo(fullPath);
        if (!info.Exists && info.LinkTarget is null)
        {
            info = new DirectoryInfo(fullPath);
        }

        return info.Exists || info.LinkTarget is not null ? ToEntry(info) : null;
    }

    /// <inheritdoc/>
    public ScanEntry? GetLinkTarget(string fullPath)
    {
        string? target = FinalLinkTargetPath.Resolve(fullPath, path => MountPoints.LinkTextOf(new FileInfo(path)));
        return target is null ? null : GetEntry(target);
    }

    /// <inheritdoc/>
    public IReadOnlyList<ScanEntry> ReadDirectory(string fullPath)
    {
        try
        {
            return [.. new DirectoryInfo(fullPath).EnumerateFileSystemInfos("*", ListEverything).Select(ToListedEntry)];
        }
        catch (Exception failure)
        {
            throw new DirectoryReadException(GoErrorText.DirectoryReadFailure(failure, fullPath, File.Exists(fullPath), IsWindows), failure);
        }
    }

    /// <inheritdoc/>
    public IReadOnlyList<string> GetMountPoints() =>
        [.. DriveInfo.GetDrives().Select(drive => GetFullPath(drive.RootDirectory.FullName))];

    /// <summary>The bytes a file of this apparent size occupies, as gdu reports it on each platform.</summary>
    /// <param name="apparentSize">The apparent size.</param>
    /// <param name="windows">Whether gdu runs on Windows (usage equals the apparent size) or Linux and macOS.</param>
    /// <returns>The disk usage.</returns>
    public static long DiskUsageOf(long apparentSize, bool windows) =>
        windows ? apparentSize : (apparentSize + UnixBlockSize - 1) / UnixBlockSize * UnixBlockSize;

    // Go lists a junction or mounted volume as neither a directory nor a symbolic link, so gdu counts a file of no bytes and
    // never goes through it (ADR-0219).
    private ScanEntry ToListedEntry(FileSystemInfo info)
    {
        ScanEntry entry = ToEntry(info);
        return MountPoints.Includes(info) ? entry with { Kind = ScanEntryKind.RegularFile, ApparentSize = 0, DiskUsage = 0 } : entry;
    }

    private ScanEntry ToEntry(FileSystemInfo info)
    {
        string? linkTarget = info.LinkTarget;
        ScanEntryKind kind = KindOf(info, linkTarget);
        long apparentSize = ApparentSizeOf(info, kind, linkTarget, IsWindows);
        string fullPath = Path.TrimEndingDirectorySeparator(info.FullName);
        if (_statusReader?.ReadWithoutFollowing(fullPath) is { } status)
        {
            return new ScanEntry(info.Name, fullPath, kind, apparentSize, status.DiskUsage, info.LastWriteTimeUtc)
            {
                Device = status.Device,
                Inode = status.Inode,
                LinkCount = status.LinkCount,
            };
        }

        return new ScanEntry(info.Name, fullPath, kind, apparentSize, ApproximateDiskUsageOf(kind, apparentSize), info.LastWriteTimeUtc);
    }

    private static ScanEntryKind KindOf(FileSystemInfo info, string? linkTarget) =>
        linkTarget is not null ? ScanEntryKind.SymbolicLink
        : info is DirectoryInfo ? ScanEntryKind.Directory
        : ScanEntryKind.RegularFile;

    private long ApproximateDiskUsageOf(ScanEntryKind kind, long apparentSize) =>
        kind == ScanEntryKind.Directory && !IsWindows ? UnixBlockSize : DiskUsageOf(apparentSize, IsWindows);

    /// <summary>The apparent size gdu reports for an entry's own record.</summary>
    /// <param name="info">The entry.</param>
    /// <param name="kind">What kind of entry it is.</param>
    /// <param name="linkTarget">A symbolic link's target text, or <see langword="null"/>.</param>
    /// <param name="windows">Whether gdu runs on Windows or Linux and macOS.</param>
    /// <returns>The apparent size: a file's length, a link's target length off Windows, 0 for a directory.</returns>
    internal static long ApparentSizeOf(FileSystemInfo info, ScanEntryKind kind, string? linkTarget, bool windows) => kind switch
    {
        ScanEntryKind.SymbolicLink => windows ? 0 : Encoding.UTF8.GetByteCount(linkTarget!),
        ScanEntryKind.Directory => 0,
        _ => ((FileInfo)info).Length,
    };
}
