using System.Collections.ObjectModel;
using Snip.Gdu.Scanner.Windows;

namespace Snip.Gdu.Scanner;

/// <summary>The file-system seam the scan reads through, so tests run in memory or on temporary directories.</summary>
public interface IScanFileSystem
{
    /// <summary>Gets a value indicating whether errors are worded as gdu words them on Windows.</summary>
    bool IsWindows { get; }

    /// <summary>Gets the separator between the names of a path.</summary>
    char DirectorySeparator { get; }

    /// <summary>Makes a path absolute and clean (no <c>.</c>, <c>..</c> or trailing separator), as Go's <c>filepath.Abs</c> does.</summary>
    /// <param name="path">The path as given on the command line.</param>
    /// <returns>The absolute, clean path.</returns>
    /// <exception cref="AbsolutePathException">The path cannot be made absolute.</exception>
    string GetFullPath(string path);

    /// <summary>Reads one entry without following a symbolic link.</summary>
    /// <param name="fullPath">The entry's absolute path.</param>
    /// <returns>The entry, or <see langword="null"/> when nothing is there.</returns>
    /// <remarks>A Windows junction is a symbolic link here, so that one given as a root can be followed; <see cref="ReadDirectory"/> lists it as a file.</remarks>
    ScanEntry? GetEntry(string fullPath);

    /// <summary>Reads what a symbolic link finally points to.</summary>
    /// <param name="fullPath">The link's absolute path.</param>
    /// <returns>The target, or <see langword="null"/> when the link is broken or leads back to itself.</returns>
    ScanEntry? GetLinkTarget(string fullPath);

    /// <summary>Reads the text a symbolic link holds, as Go's <c>os.Readlink</c> returns it (gdu's <c>--show-symlink-target</c>).</summary>
    /// <param name="fullPath">The link's absolute path.</param>
    /// <returns>The link's text, unresolved, or <see langword="null"/> when nothing there is a link.</returns>
    /// <remarks>The default reads the real disk through <see cref="FileSystemInfo.LinkTarget"/>; an in-memory seam overrides it.</remarks>
    string? ReadLinkText(string fullPath) => MountPoints.LinkTextOf(new FileInfo(fullPath));

    /// <summary>Lists a directory's entries, in any order; a Windows junction or mounted volume is a regular file of no bytes, as gdu counts it.</summary>
    /// <param name="fullPath">The directory's absolute path.</param>
    /// <returns>Its entries.</returns>
    /// <exception cref="DirectoryReadException">The directory cannot be read.</exception>
    IReadOnlyList<ScanEntry> ReadDirectory(string fullPath);

    /// <summary>Lists the absolute paths where file systems are mounted.</summary>
    /// <returns>The mount points.</returns>
    IReadOnlyList<string> GetMountPoints();

    /// <summary>Tells the device mounted on each mount point, as the system's mount table has it, without asking the mount.</summary>
    /// <returns>Device numbers by mount point; none where the system does not say, as on Windows and macOS.</returns>
    IReadOnlyDictionary<string, ulong> GetMountedDeviceNumbers() => ReadOnlyDictionary<string, ulong>.Empty;
}
