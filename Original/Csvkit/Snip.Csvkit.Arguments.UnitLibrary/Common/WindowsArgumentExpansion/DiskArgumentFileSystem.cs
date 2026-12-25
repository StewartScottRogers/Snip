using System.IO.Enumeration;

namespace Snip.Csvkit.Arguments.Common.WindowsArgumentExpansion;

/// <summary>
/// The real file system. A link to a directory counts as a directory even when its target is missing, where
/// Python's <c>isdir</c> says no; nothing can be listed through such a link either way.
/// </summary>
public sealed class DiskArgumentFileSystem : IArgumentFileSystem
{
    /// <inheritdoc/>
    public bool Exists(string path) => Path.Exists(path);

    /// <inheritdoc/>
    public bool IsDirectory(string path) => Directory.Exists(path);

    /// <inheritdoc/>
    public IReadOnlyList<string> ListNames(string directory)
    {
        // On Windows no directory is named by spaces alone, and nowhere by a null character; .NET throws for both instead of reporting an error to pass over.
        if (directory.Contains('\0') || directory.Trim(' ').Length == 0)
        {
            return [];
        }

        List<string> names = [];
        using NameEnumerator enumerator = new(directory);
        while (enumerator.MoveNext())
        {
            names.Add(enumerator.Current);
        }

        return names;
    }

    // glob's _iterdir ends quietly on any OSError, so every enumeration error is passed over.
    private sealed class NameEnumerator(string directory)
        : FileSystemEnumerator<string>(directory, new EnumerationOptions { AttributesToSkip = FileAttributes.None, IgnoreInaccessible = true })
    {
        protected override string TransformEntry(ref FileSystemEntry entry) => entry.FileName.ToString();

        protected override bool ContinueOnError(int error) => true;
    }
}
