using System.Diagnostics.CodeAnalysis;
using System.Text;
using Snip.Gdu.Scanner.Unix;
using Snip.Gdu.Scanner.Windows;
using Snip.UnixPaths;

namespace Snip.Gdu.Scanner;

/// <summary>The scan's file-system seam on the real disk, through <c>System.IO</c> on Windows and the C library on Linux and macOS.</summary>
/// <remarks>
/// On Linux and macOS this machine's scan reads each entry's <c>lstat</c> (ADR-0142), as gdu does: disk usage is the
/// allocated blocks times 512, and the device, inode and link count let a file with several hard links count once.
/// Without <c>lstat</c> (the <see cref="SystemScanFileSystem(bool)"/> constructor, or a C library or processor it
/// does not know) disk usage off Windows is the apparent size rounded up to whole 4096-byte blocks, a directory's own
/// disk usage is taken as 4096 bytes, and no hard link is detected. On Windows gdu itself reports a file's disk usage as
/// <see cref="WindowsDiskUsage"/> has it, and a directory's own as 0 bytes, which this matches. A directory's own apparent size is
/// 0 everywhere: gdu 6.0.0 adds up only its children's apparent sizes (measured on Windows and Linux).
/// Where <c>lstat</c> is known, directories and links are read there by their bytes too (ADR-0297): .NET turns a name that is not
/// UTF-8 into one that is not there, and then the whole directory was lost.
/// </remarks>
public sealed class SystemScanFileSystem : IScanFileSystem
{
    private readonly IUnixFileStatusReader? _statusReader;
    private readonly UnixScanFiles? _unixFiles;
    private readonly Func<string, long?> _findSizeOnDisk;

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
    /// directories, links and <c>lstat</c> by their bytes on Linux and macOS.
    /// </summary>
    public SystemScanFileSystem()
        : this(OperatingSystem.IsWindows(), LibcFileStatusReader.ForThisMachine(), LibcDirectoryReader.ForThisMachine())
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
    /// <param name="directoryReader">Reads directories and links by their bytes, or <see langword="null"/> to read them through <c>System.IO</c>.</param>
    /// <param name="findSizeOnDisk">Finds the bytes a compressed or sparse file occupies on Windows, or <see langword="null"/> to ask Windows.</param>
    internal SystemScanFileSystem(
        bool windows, IUnixFileStatusReader? statusReader, IUnixDirectoryReader? directoryReader = null, Func<string, long?>? findSizeOnDisk = null)
    {
        IsWindows = windows;
        _statusReader = statusReader;
        _findSizeOnDisk = findSizeOnDisk ?? SizeOnDisk.Find;
        _unixFiles = statusReader is not null && directoryReader is not null ? new UnixScanFiles(directoryReader, statusReader) : null;
    }

    /// <inheritdoc/>
    public bool IsWindows { get; }

    /// <inheritdoc/>
    public char DirectorySeparator => Path.DirectorySeparatorChar;

    /// <inheritdoc/>
    /// <remarks>
    /// The empty path is the current directory, as Go's <c>filepath.Abs</c> has it. An 8.3 short name stays one (ADR-0389).
    /// Windows refuses a path of only spaces, or one longer than 32,766 characters once absolute.
    /// No path holds a NUL; the text for one is Go's for an invalid argument, not compared with gdu, whose command line cannot carry one.
    /// </remarks>
    public string GetFullPath(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        string absolute = _unixFiles is null || Path.IsPathRooted(path) ? path : Path.Join(FindUnixWorkingDirectory(), path);
        return ReasonNoPath(absolute, IsWindows) is string reason
            ? throw new AbsolutePathException(reason)
            : Path.TrimEndingDirectorySeparator(MakeAbsolute(absolute.Length == 0 ? "." : absolute));
    }

    // Only Windows refuses a path here, for its length; Go gives the system's words too.
    [ExcludeFromCodeCoverage(Justification = "Only one of the two ways is taken on any one system.")]
    private static string MakeAbsolute(string path) => OperatingSystem.IsWindows() ? WindowsFullPath.Of(path) : Path.GetFullPath(path);

    private static string? ReasonNoPath(string path, bool windows)
    {
        if (path.Contains('\0', StringComparison.Ordinal))
        {
            return windows ? UnusablePath.InvalidArgument : GoErrorText.StatFailure(path, UnusablePath.InvalidArgument, windows);
        }

        return windows && UnusablePath.IsOnlySpaces(path) ? WindowsFullPath.NoPathSyntax : null;
    }

    private string FindUnixWorkingDirectory() =>
        UnixWorkingDirectory.Find(this, Environment.GetEnvironmentVariable("PWD"), PathFiles.WorkingDirectory);

    /// <inheritdoc/>
    public ScanEntry? GetEntry(string fullPath)
    {
        if (UnusablePath.ReasonFor(fullPath, IsWindows) is not null)
        {
            return null;
        }

        return _unixFiles is null ? GetSystemEntry(fullPath) : _unixFiles.GetEntry(fullPath);
    }

    // .NET refuses the empty path, and nothing can have it.
    private ScanEntry? GetSystemEntry(string fullPath) => fullPath.Length == 0 ? null : FindSystemEntry(fullPath);

    private ScanEntry? FindSystemEntry(string fullPath)
    {
        FileSystemInfo info = new FileInfo(fullPath);
        if (!info.Exists && info.LinkTarget is null)
        {
            info = new DirectoryInfo(fullPath);
        }

        return info.Exists || info.LinkTarget is not null ? ToEntry(info, Path.TrimEndingDirectorySeparator(MakeAbsolute(fullPath))) : null;
    }

    /// <inheritdoc/>
    public ScanEntry? GetLinkTarget(string fullPath)
    {
        string? target = FinalLinkTargetPath.Resolve(fullPath, ReadLinkText);
        return target is null ? null : GetEntry(target);
    }

    /// <inheritdoc/>
    public string? ReadLinkText(string fullPath)
    {
        if (UnusablePath.ReasonFor(fullPath, IsWindows) is not null)
        {
            return null;
        }

        return _unixFiles is null ? MountPoints.LinkTextOf(new FileInfo(fullPath)) : _unixFiles.ReadLinkText(fullPath);
    }

    /// <inheritdoc/>
    public IReadOnlyList<ScanEntry> ReadDirectory(string fullPath) =>
        _unixFiles is null ? ReadSystemDirectory(fullPath) : _unixFiles.ReadDirectory(fullPath);

    private IReadOnlyList<ScanEntry> ReadSystemDirectory(string fullPath)
    {
        try
        {
            DirectoryInfo directory = new(fullPath);
            string path = MakeAbsolute(fullPath);
            return [.. directory.EnumerateFileSystemInfos("*", ListEverything).Select(info => ToListedEntry(info, Path.Join(path, info.Name)))];
        }
        catch (Exception failure)
        {
            throw new DirectoryReadException(GoErrorText.DirectoryReadFailure(failure, File.Exists(fullPath), IsWindows), failure);
        }
    }

    /// <inheritdoc/>
    public IReadOnlyList<string> GetMountPoints() =>
        [.. DriveInfo.GetDrives().Select(drive => GetFullPath(drive.RootDirectory.FullName))];

    /// <inheritdoc/>
    public IReadOnlyDictionary<string, ulong> GetMountedDeviceNumbers() => LinuxMountNumbers.Read(LinuxMountNumbers.TablePath);

    /// <summary>The bytes a file of this apparent size occupies, as gdu reports it on each platform.</summary>
    /// <param name="apparentSize">The apparent size.</param>
    /// <param name="windows">Whether gdu runs on Windows (usage equals the apparent size, but see <see cref="WindowsDiskUsage"/>) or Linux and macOS.</param>
    /// <returns>The disk usage.</returns>
    public static long DiskUsageOf(long apparentSize, bool windows) =>
        windows ? apparentSize : (apparentSize + UnixBlockSize - 1) / UnixBlockSize * UnixBlockSize;

    // Go lists a junction or mounted volume as neither a directory nor a symbolic link, so gdu counts a file of no bytes and
    // never goes through it (ADR-0219).
    private ScanEntry ToListedEntry(FileSystemInfo info, string fullPath)
    {
        ScanEntry entry = ToEntry(info, fullPath);
        return MountPoints.Includes(info) ? entry with { Kind = ScanEntryKind.RegularFile, ApparentSize = 0, DiskUsage = 0 } : entry;
    }

    // The path is not taken from the info, which has long names in the place of short ones.
    private ScanEntry ToEntry(FileSystemInfo info, string fullPath)
    {
        string? linkTarget = info.LinkTarget;
        ScanEntryKind kind = KindOf(info, linkTarget);
        long apparentSize = ApparentSizeOf(info, kind, linkTarget, IsWindows);
        if (_statusReader?.ReadWithoutFollowing(fullPath) is { } status)
        {
            return new ScanEntry(info.Name, fullPath, kind, apparentSize, status.DiskUsage, info.LastWriteTimeUtc)
            {
                Device = status.Device,
                Inode = status.Inode,
                LinkCount = status.LinkCount,
            };
        }

        return new ScanEntry(info.Name, fullPath, kind, apparentSize, DiskUsageWithoutStatus(info, kind, apparentSize, fullPath), info.LastWriteTimeUtc);
    }

    private static ScanEntryKind KindOf(FileSystemInfo info, string? linkTarget) =>
        linkTarget is not null ? ScanEntryKind.SymbolicLink
        : info is DirectoryInfo ? ScanEntryKind.Directory
        : ScanEntryKind.RegularFile;

    private long DiskUsageWithoutStatus(FileSystemInfo info, ScanEntryKind kind, long apparentSize, string fullPath) => kind switch
    {
        ScanEntryKind.RegularFile when IsWindows => WindowsDiskUsage.Of(info.Attributes, apparentSize, fullPath, _findSizeOnDisk),
        ScanEntryKind.Directory when !IsWindows => UnixBlockSize,
        _ => DiskUsageOf(apparentSize, IsWindows),
    };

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
