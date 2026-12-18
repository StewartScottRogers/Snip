using System.Text;

namespace Snip.Gdu.Scanner;

/// <summary>The scan's file-system seam on the real disk, through <c>System.IO</c>.</summary>
/// <remarks>
/// The base class library exposes no inode, device, link count or allocated block count, so hard links are not
/// detected here, and on Linux and macOS disk usage is the apparent size rounded up to whole 4096-byte blocks and a
/// directory's own disk usage is taken as 4096 bytes. On Windows gdu itself reports disk usage equal to the apparent size
/// and a directory's own disk usage as 0 bytes, which this matches. A directory's own apparent size is 0 everywhere:
/// gdu 6.0.0 adds up only its children's apparent sizes (measured on Windows and Linux).
/// </remarks>
public sealed class SystemScanFileSystem : IScanFileSystem
{
    /// <summary>The block size disk usage is rounded up to on Linux and macOS.</summary>
    public const long UnixBlockSize = 4096;

    private static readonly EnumerationOptions ListEverything = new()
    {
        AttributesToSkip = 0,
        IgnoreInaccessible = false,
        RecurseSubdirectories = false,
        ReturnSpecialDirectories = false,
    };

    /// <summary>Initializes a new instance of the <see cref="SystemScanFileSystem"/> class for this machine's platform.</summary>
    public SystemScanFileSystem()
        : this(OperatingSystem.IsWindows())
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SystemScanFileSystem"/> class.</summary>
    /// <param name="windows">Whether sizes and errors follow gdu on Windows or on Linux and macOS.</param>
    public SystemScanFileSystem(bool windows) => IsWindows = windows;

    /// <inheritdoc/>
    public bool IsWindows { get; }

    /// <inheritdoc/>
    public char DirectorySeparator => Path.DirectorySeparatorChar;

    /// <inheritdoc/>
    public string GetFullPath(string path) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));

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
        FileSystemInfo? target = new FileInfo(fullPath).ResolveLinkTarget(returnFinalTarget: true);
        return target is { Exists: true } ? ToEntry(target) : null;
    }

    /// <inheritdoc/>
    public IReadOnlyList<ScanEntry> ReadDirectory(string fullPath)
    {
        try
        {
            return [.. new DirectoryInfo(fullPath).EnumerateFileSystemInfos("*", ListEverything).Select(ToEntry)];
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

    private ScanEntry ToEntry(FileSystemInfo info)
    {
        string? linkTarget = info.LinkTarget;
        ScanEntryKind kind = linkTarget is not null ? ScanEntryKind.SymbolicLink
            : info is DirectoryInfo ? ScanEntryKind.Directory
            : ScanEntryKind.RegularFile;
        long apparentSize = ApparentSizeOf(info, kind, linkTarget, IsWindows);
        long diskUsage = kind == ScanEntryKind.Directory && !IsWindows ? UnixBlockSize : DiskUsageOf(apparentSize, IsWindows);
        return new ScanEntry(info.Name, Path.TrimEndingDirectorySeparator(info.FullName), kind, apparentSize, diskUsage, info.LastWriteTimeUtc);
    }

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
