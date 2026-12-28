using Snip.Gdu.Scanner.ExclusiveUsage;
using Snip.Gdu.Scanner.Unix;
using Snip.UnixPaths;

namespace Snip.Gdu.Scanner;

/// <summary>gdu's scan options: <c>--sequential</c>, <c>--max-cores</c>, <c>--no-cross</c>, <c>--follow-symlinks</c>, <c>--show-annexed-size</c>, <c>--exclusive-size</c> and <c>--archive-browsing</c>.</summary>
public sealed record ScanOptions
{
    /// <summary>Gets a value indicating whether directories are scanned one at a time (<c>--sequential</c>).</summary>
    public bool Sequential { get; init; }

    /// <summary>Gets how many directories are read at once (<c>--max-cores</c>); outside 1 to the processor count it means the processor count.</summary>
    public int MaxCores { get; init; } = Environment.ProcessorCount;

    /// <summary>Gets a value indicating whether file systems mounted below a root, and directories on another device than their parent, are left out (<c>--no-cross</c>).</summary>
    public bool NoCross { get; init; }

    /// <summary>Gets a value indicating whether a directory on another device than the one that holds it is left out, mounted or not (a btrfs subvolume), as <see cref="NoCross"/> also does; alone, without looking for mount points.</summary>
    public bool LeaveOutOtherDevices { get; init; }

    /// <summary>Gets the absolute paths of directories left out besides those of <see cref="NoCross"/>: what is mounted below a disk chosen from <c>--show-disks</c>.</summary>
    public IReadOnlyList<string> LeftOutMountPoints { get; init; } = [];

    /// <summary>Gets a value indicating whether a symbolic link to a file counts that file's size (<c>--follow-symlinks</c>).</summary>
    public bool FollowSymlinks { get; init; }

    /// <summary>Gets a value indicating whether a followed symbolic link to a git-annex file that is not there counts the size in its key (<c>--show-annexed-size</c>); without <see cref="FollowSymlinks"/> it changes nothing, as in gdu.</summary>
    public bool ShowAnnexedSize { get; init; }

    /// <summary>Gets what tells the bytes a file alone uses from those it shares, so that only the first count as its disk usage (<c>--exclusive-size</c>); <see langword="null"/> to count every allocated byte.</summary>
    public ISharedUsageMeter? SharedUsageMeter { get; init; }

    /// <summary>Gets a value indicating whether zip, jar and tar files are read as directories (<c>--archive-browsing</c>).</summary>
    public bool BrowseArchives { get; init; }

    /// <summary>Gets what opens an archive, from its absolute path, as a stream that can seek; the default opens it on the disk.</summary>
    public Func<string, Stream> OpenArchive { get; init; } = OpenOnDisk;

    /// <summary>Gets what is told of everything the scan leaves out or cannot read; <see langword="null"/> for nothing.</summary>
    public IScanLog? Log { get; init; }

    /// <summary>Gets what counts what the scan finds while it runs; <see langword="null"/> when nobody asks. A <see cref="ScanTally"/> counts one scan.</summary>
    public ScanTally? Tally { get; init; }

    /// <summary>Gets what is told of what the scan finds while it runs, so that it can be shown before the scan is over; <see langword="null"/> when nobody asks. A <see cref="ScanFindings"/> serves one scan.</summary>
    public ScanFindings? Findings { get; init; }

    /// <summary>Gets how many directories are read at once, as gdu caps <see cref="MaxCores"/>.</summary>
    /// <param name="processorCount">The machine's processor count.</param>
    /// <returns>The degree of parallelism.</returns>
    public int EffectiveCores(int processorCount) =>
        MaxCores >= 1 && MaxCores <= processorCount ? MaxCores : processorCount;

    /// <summary>Opens a file on the disk to read it, following a symbolic link, while others may write or delete it.</summary>
    /// <param name="fullPath">The absolute path of the file.</param>
    /// <returns>The file.</returns>
    public static Stream OpenOnDisk(string fullPath) => OpenOnDisk(fullPath, OperatingSystem.IsWindows(), UnixFiles.OpenFile);

    /// <summary>Opens a file on the disk to read it, through the C library when its name off Windows is not UTF-8: .NET would open another file.</summary>
    /// <param name="fullPath">The absolute path of the file.</param>
    /// <param name="windows">Whether this is Windows, whose names are not bytes.</param>
    /// <param name="openByBytes">Opens a file by the bytes its path stands for.</param>
    /// <returns>The file.</returns>
    internal static Stream OpenOnDisk(string fullPath, bool windows, Func<string, Stream> openByBytes) =>
        !windows && PathBytes.HasByteOutsideUtf8(fullPath)
            ? openByBytes(fullPath)
            : new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
}
