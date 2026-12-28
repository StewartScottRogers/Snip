namespace Snip.Conformance.Gdu;

/// <summary>
/// A temporary directory this makes and marks, holding the only tree <see cref="GduDeletingScreen"/> may delete from. Before each
/// key that deletes, <see cref="RefusalToDeleteIn"/> checks it again: deleting cannot be undone, so what is not certain is refused,
/// and a check that cannot read the disk throws, which sends no key either.
/// </summary>
internal sealed class MarkedTemporaryTree : IDisposable
{
    private const string NamePrefix = "snip-gdu-delete-";
    private const string MarkerName = "snip-test-may-delete-here";

    private readonly string token = Guid.NewGuid().ToString("N");

    private MarkedTemporaryTree(string rootPath) => RootPath = rootPath;

    /// <summary>Gets the temporary directory: the marker, and whatever the programs need that is not listed.</summary>
    public string RootPath { get; }

    /// <summary>Gets the directory both programs list, in <see cref="RootPath"/>. It is there once the caller has written it.</summary>
    public string TreePath => Path.Combine(RootPath, "tree");

    /// <summary>Gets the path of the marker file, which holds a token only this object knows.</summary>
    public string MarkerPath => Path.Combine(RootPath, MarkerName);

    /// <summary>Makes a new temporary directory and marks it.</summary>
    /// <returns>It; disposing this deletes it.</returns>
    public static MarkedTemporaryTree Create()
    {
        MarkedTemporaryTree tree = new(Directory.CreateTempSubdirectory(NamePrefix).FullName);
        File.WriteAllText(tree.MarkerPath, tree.token);
        return tree;
    }

    /// <summary>Tells why nothing may be deleted in a listed directory.</summary>
    /// <param name="listedPath">The path a program says it lists.</param>
    /// <returns>
    /// <see langword="null"/> only when the path is <see cref="TreePath"/> to the letter, <see cref="RootPath"/> is still a marked
    /// directory of the temporary directory, and nothing in it, itself included, is a link.
    /// </returns>
    public string? RefusalToDeleteIn(string listedPath)
    {
        if (!string.Equals(listedPath, TreePath, StringComparison.Ordinal))
        {
            return $"the listed directory '{listedPath}' is not the marked tree '{TreePath}'";
        }

        if (!IsInTemporaryDirectory())
        {
            return $"'{RootPath}' is not a directory this made in the temporary directory";
        }

        if (!IsPlainDirectory(RootPath) || !IsPlainDirectory(TreePath))
        {
            return $"'{TreePath}' is missing, or is a link or below one";
        }

        if (!IsMarked())
        {
            return $"'{RootPath}' does not carry this test's marker";
        }

        return FindLink(new DirectoryInfo(RootPath)) is string link ? $"'{link}' is a link, which may lead out of the tree" : null;
    }

    /// <summary>Deletes the temporary directory, and of a link in it only the link.</summary>
    public void Dispose()
    {
        DirectoryInfo root = new(RootPath);
        if (IsInTemporaryDirectory() && IsPlainDirectory(RootPath))
        {
            DeleteWithoutFollowingLinks(root);
        }
    }

    private static bool IsLink(FileSystemInfo entry) => entry.Attributes.HasFlag(FileAttributes.ReparsePoint);

    private static bool IsPlainDirectory(string path)
    {
        DirectoryInfo directory = new(path);
        return directory.Exists && !IsLink(directory);
    }

    // Every entry, hidden ones too, and no directory that is a link is entered.
    private static IEnumerable<FileSystemInfo> EntriesOf(DirectoryInfo directory) =>
        directory.EnumerateFileSystemInfos("*", new EnumerationOptions { AttributesToSkip = 0, IgnoreInaccessible = false });

    private static string? FindLink(DirectoryInfo root)
    {
        Stack<DirectoryInfo> pending = new([root]);
        while (pending.TryPop(out DirectoryInfo? directory))
        {
            foreach (FileSystemInfo entry in EntriesOf(directory))
            {
                if (IsLink(entry))
                {
                    return entry.FullName;
                }

                if (entry is DirectoryInfo below)
                {
                    pending.Push(below);
                }
            }
        }

        return null;
    }

    // Deleting a link, without recursion, removes the link alone.
    private static void DeleteWithoutFollowingLinks(DirectoryInfo directory)
    {
        foreach (FileSystemInfo entry in EntriesOf(directory).ToArray())
        {
            if (entry is DirectoryInfo below && !IsLink(below))
            {
                DeleteWithoutFollowingLinks(below);
            }
            else
            {
                entry.Delete();
            }
        }

        directory.Delete();
    }

    private bool IsInTemporaryDirectory()
    {
        string temporary = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.GetTempPath()));
        StringComparison comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        return Path.GetFileName(RootPath).StartsWith(NamePrefix, StringComparison.Ordinal)
            && string.Equals(Path.GetDirectoryName(RootPath), temporary, comparison);
    }

    private bool IsMarked()
    {
        FileInfo marker = new(MarkerPath);
        return marker.Exists && !IsLink(marker) && File.ReadAllText(marker.FullName) == token;
    }
}
