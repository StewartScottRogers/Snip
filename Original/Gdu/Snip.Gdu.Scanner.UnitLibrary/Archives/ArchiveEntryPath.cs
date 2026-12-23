namespace Snip.Gdu.Scanner.Archives;

/// <summary>
/// The names of an entry's path inside its archive (gdu's <c>archiveEntryPath</c>). Whoever made the archive chose the
/// path, so the parts that would climb out of it or start elsewhere (<c>..</c>, a leading <c>/</c>, a Windows drive)
/// are dropped.
/// </summary>
internal static class ArchiveEntryPath
{
    /// <summary>Splits an entry's path into names that each name an entry of a directory.</summary>
    /// <param name="path">The path as the archive holds it.</param>
    /// <param name="windows">Whether <c>\</c> separates names too, and a name cannot start with a drive.</param>
    /// <returns>The names, outermost first: none when the path names nothing inside the archive.</returns>
    public static string[] NamesOf(string path, bool windows) =>
        [.. path.Split(windows ? ['/', '\\'] : ['/'], StringSplitOptions.RemoveEmptyEntries).Where(name => IsEntryName(name, windows))];

    private static bool IsEntryName(string name, bool windows) =>
        name is not ("." or "..") && !name.Contains('\0') && !(windows && StartsWithDrive(name));

    // Go's filepath.VolumeName: a colon in the second byte, whatever the first.
    private static bool StartsWithDrive(string name) => name.Length >= 2 && name[1] == ':' && char.IsAscii(name[0]);
}
