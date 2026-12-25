namespace Snip.Bat.Wildcards;

/// <summary>The real disk, for the search for a wildcard's matches. It opens no file.</summary>
internal sealed class DiskWildcardFiles : IWildcardFiles
{
    /// <inheritdoc/>
    public bool Exists(string path) => Path.Exists(path);

    /// <inheritdoc/>
    public bool IsDirectory(string path) => Directory.Exists(path) && LeadsToDirectory(new DirectoryInfo(path));

    /// <inheritdoc/>
    public IReadOnlyList<WildcardEntry>? List(string directory)
    {
        try
        {
            return [.. new DirectoryInfo(directory).EnumerateFileSystemInfos().Select(entry => new WildcardEntry(entry.Name, entry is DirectoryInfo && LeadsToDirectory(entry)))];
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    // .NET calls a link a directory by what it was made for, and Rust by what it leads to.
    private static bool LeadsToDirectory(FileSystemInfo directory)
    {
        try
        {
            return directory.ResolveLinkTarget(returnFinalTarget: true)?.Exists ?? true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return false; // Links that go round in a circle, or one that may not be read.
        }
    }
}
