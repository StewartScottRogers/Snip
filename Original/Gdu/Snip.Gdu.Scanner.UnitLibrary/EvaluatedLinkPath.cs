using System.Diagnostics.CodeAnalysis;
using Snip.Gdu.Scanner.Windows;

namespace Snip.Gdu.Scanner;

/// <summary>Finds the path a file has once every symbolic link in its path is followed, as Go's <c>filepath.EvalSymlinks</c> gives it.</summary>
public static class EvaluatedLinkPath
{
    /// <summary>Follows every link in a path to something that is there.</summary>
    /// <param name="path">The path as given, absolute or from the working directory.</param>
    /// <param name="files">The file system to look in.</param>
    /// <returns>
    /// The clean path without a link, relative when the path and its links are, with each name as the directory holds it on Windows,
    /// never a short one; or <see langword="null"/> when Go gives none: something on the way is missing, a link leads back to itself, a file is given as
    /// a directory, or the path goes through a Windows junction.
    /// </returns>
    public static string? Evaluate(string path, IScanFileSystem files)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(files);
        if (IsFromTheDirectoryOfADrive(path))
        {
            return null;
        }

        bool isThere = true;
        string? resolved = FinalLinkTargetPath.Resolve(path, next =>
        {
            isThere = isThere && files.GetEntry(next) is not null && !MountPoints.HasMountPointTagAt(next);
            return isThere ? files.ReadLinkText(next) : null;
        });
        return isThere && resolved is not null && !IsFileGivenAsDirectory(path, resolved, files) ? AsHeldByItsDirectory(resolved, files) : null;
    }

    /// <summary>
    /// Whether a path leads through a link of Linux's <c>/proc/N/fd</c>, as <c>/dev/stdout</c> does. Such a link always leads to an open
    /// file, pipe or socket, also when its text names none.
    /// </summary>
    /// <param name="fullPath">The absolute path.</param>
    /// <param name="files">The file system to look in.</param>
    /// <returns><see langword="true"/> when such a link is on the way.</returns>
    public static bool LeadsToOpenFile(string fullPath, IScanFileSystem files)
    {
        ArgumentNullException.ThrowIfNull(fullPath);
        ArgumentNullException.ThrowIfNull(files);
        bool isOpen = false;
        FinalLinkTargetPath.Resolve(fullPath, next =>
        {
            string? text = files.ReadLinkText(next);
            isOpen |= text is not null && IsInADescriptorDirectory(next);
            return text;
        });
        return isOpen && !files.IsWindows;
    }

    private static bool IsInADescriptorDirectory(string link)
    {
        string[] names = link[Path.GetPathRoot(link)!.Length..].Split(Path.DirectorySeparatorChar);
        return names is ["proc", _, .., "fd", _];
    }

    // C:x, which leads from a directory of its own and has no clean form Path.Join could build.
    private static bool IsFromTheDirectoryOfADrive(string path) => Path.IsPathRooted(path) && Path.GetPathRoot(path)!.EndsWith(':');

    private static bool IsFileGivenAsDirectory(string path, string resolved, IScanFileSystem files) =>
        Path.EndsInDirectorySeparator(path) && files.GetEntry(resolved) is { Kind: not ScanEntryKind.Directory };

    private static string AsHeldByItsDirectory(string resolved, IScanFileSystem files)
    {
        if (resolved.Length == 0)
        {
            return ".";
        }

        return files.IsWindows ? WithNamesAsHeld(resolved) : resolved;
    }

    private static string WithNamesAsHeld(string resolved)
    {
        string held = Path.GetPathRoot(resolved)!;
        foreach (string name in resolved[held.Length..].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
        {
            held = Path.Join(held, name == ".." ? name : NameHeldIn(held, name));
        }

        return held;
    }

    // A directory that may not be listed keeps the name as it was given.
    [ExcludeFromCodeCoverage(Justification = "Off Windows, where only a test's disk says that it is Windows, there is no such name to find.")]
    private static string NameHeldIn(string directory, string name) =>
        OperatingSystem.IsWindows() && HeldDirectoryEntry.Find(Path.GetFullPath(Path.Join(directory, name))) is { } entry ? entry.Name : name;
}
