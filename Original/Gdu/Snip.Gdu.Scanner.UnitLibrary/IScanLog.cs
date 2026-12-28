namespace Snip.Gdu.Scanner;

/// <summary>Told what a scan leaves out and could not read, as it happens; the scan calls it from several threads at once.</summary>
public interface IScanLog
{
    /// <summary>A directory was left out, by a filter or as a file system mounted below a root.</summary>
    /// <param name="fullPath">The directory's absolute path.</param>
    void DirectoryIgnored(string fullPath);

    /// <summary>A directory was left out by <c>--no-cross</c> for lying on another device than the directory that holds it.</summary>
    /// <param name="fullPath">The directory's absolute path.</param>
    void DirectoryOnAnotherDeviceIgnored(string fullPath);

    /// <summary>A file was left out by its name alone.</summary>
    /// <param name="name">The file's name.</param>
    void FileIgnoredByName(string name);

    /// <summary>A directory, or an entry of one, could not be read.</summary>
    /// <param name="fullPath">Its absolute path.</param>
    /// <param name="error">Go's whole error, with the operation and the path it was given.</param>
    void ReadFailed(string fullPath, string error);
}
