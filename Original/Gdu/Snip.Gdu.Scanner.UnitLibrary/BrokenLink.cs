namespace Snip.Gdu.Scanner;

/// <summary>Tells why a symbolic link that leads nowhere cannot be read, in Go's words.</summary>
internal static class BrokenLink
{
    /// <summary>Why the system cannot follow a link: what it finally names is missing, or it leads back to itself.</summary>
    /// <param name="linkPath">The link's absolute path.</param>
    /// <param name="fileSystem">The file system it is on.</param>
    /// <returns>Go's error text, without the operation and the path.</returns>
    public static string ReasonNotFollowed(string linkPath, IScanFileSystem fileSystem)
    {
        string path = linkPath;
        for (int links = 0; links <= FinalLinkTargetPath.MaximumLinks; links++)
        {
            string? text = fileSystem.ReadLinkText(path);
            if (text is null)
            {
                return ReasonMissing(path, fileSystem);
            }

            path = fileSystem.GetFullPath(Path.IsPathRooted(text) ? text : ScanRoots.ParentOf(path, fileSystem.DirectorySeparator) + fileSystem.DirectorySeparator + text);
        }

        return GoErrorText.LinkLoop(fileSystem.IsWindows);
    }

    /// <summary>Why nothing is at a path: it is missing, or what is above it is no directory.</summary>
    /// <param name="fullPath">The absolute path.</param>
    /// <param name="fileSystem">The file system it is on.</param>
    /// <returns>Go's error text, without the operation and the path.</returns>
    public static string ReasonMissing(string fullPath, IScanFileSystem fileSystem) =>
        GoErrorText.MissingEntry(ScanRoots.EntryThroughLink(ScanRoots.ParentOf(fullPath, fileSystem.DirectorySeparator), fileSystem), fileSystem.IsWindows);
}
