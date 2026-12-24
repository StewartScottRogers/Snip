namespace Snip.Eza.Git.Status;

/// <summary>
/// The names in each directory of a working tree, read once. A directory behind a link holds nothing here: git does not
/// go through one. One instance is not safe to share between threads.
/// </summary>
/// <param name="top">The full path of the top of the working tree.</param>
/// <param name="comparer">Compares names, by core.ignorecase.</param>
internal sealed class GitWorkTreeFiles(string top, StringComparer comparer)
{
    private static readonly EnumerationOptions EveryEntry = new() { AttributesToSkip = FileAttributes.None, IgnoreInaccessible = false };
    private static readonly Dictionary<string, FileSystemInfo> Nothing = [];
    private readonly Dictionary<string, Dictionary<string, FileSystemInfo>> directories = new(StringComparer.Ordinal);

    /// <summary>Gets the full path of the top of the working tree.</summary>
    public string Top => top;

    /// <summary>Returns whether an entry is a directory itself, not a link to one.</summary>
    /// <param name="entry">The entry.</param>
    /// <returns><see langword="true"/> for a directory.</returns>
    public static bool IsDirectory(FileSystemInfo entry) => entry is DirectoryInfo && entry.LinkTarget is null;

    /// <summary>Returns the entries of a directory by name.</summary>
    /// <param name="directory">Its path relative to the top.</param>
    /// <returns>The entries; none when it is not a directory, is reached through a link, cannot be read or is gone, as eza 0.23.5 has it.</returns>
    public IReadOnlyDictionary<string, FileSystemInfo> EntriesOf(string directory)
    {
        if (!directories.TryGetValue(directory, out Dictionary<string, FileSystemInfo>? entries))
        {
            entries = PathOf(directory) is string path ? Read(path) : Nothing;
            directories[directory] = entries;
        }

        return entries;
    }

    /// <summary>Returns the entry at a path.</summary>
    /// <param name="path">The path relative to the top, which is not the top.</param>
    /// <returns>The entry, or <see langword="null"/> when none is there.</returns>
    public FileSystemInfo? Find(string path)
    {
        (string directory, string name) = GitPath.Split(path);
        return EntriesOf(directory).GetValueOrDefault(name);
    }

    // The name on disk may be in another case than the one asked for.
    private string? PathOf(string directory)
    {
        if (directory.Length == 0)
        {
            return top;
        }

        return Find(directory) is { } entry && IsDirectory(entry) ? entry.FullName : null;
    }

    private Dictionary<string, FileSystemInfo> Read(string path)
    {
        Dictionary<string, FileSystemInfo> entries = new(comparer);
        try
        {
            foreach (FileSystemInfo entry in new DirectoryInfo(path).EnumerateFileSystemInfos("*", EveryEntry))
            {
                entries[entry.Name] = entry;
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return Nothing;
        }

        return entries;
    }
}
