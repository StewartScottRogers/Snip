namespace Snip.Eza.Git.Objects;

/// <summary>Flattens a tree into every non-directory path under it, with its mode and blob id.</summary>
public static class GitTreeFlattener
{
    private const int DirectoryMode = 0x4000;

    // A tree can hold one subtree many times over, so a few objects can stand for more paths than any disk holds.
    private const int MaximumEntryCount = 2_000_000;
    private const int MaximumDepth = 255;
    private const int MaximumPathLength = 4096;

    /// <summary>
    /// Flattens the tree of HEAD's commit; empty when HEAD's branch is unborn, and, as eza 0.23.5 has it, when the repository
    /// does not hold the commit or its tree.
    /// </summary>
    /// <param name="location">The repository.</param>
    /// <returns>Each path ('/'-separated, relative to the work tree) and its mode and blob id.</returns>
    /// <exception cref="InvalidDataException">HEAD, the commit or a tree is malformed, or a tree further down is missing.</exception>
    public static IReadOnlyDictionary<string, GitTreeFile> FlattenHead(GitRepositoryLocation location)
    {
        Dictionary<string, GitTreeFile> files = new(StringComparer.Ordinal);
        if (GitReferenceReader.ReadHead(location).CommitId is not string commitId)
        {
            return files;
        }

        GitObjectDatabase database = GitObjectDatabase.Open(location);
        if (database.ReadContentOrNull(commitId, GitObjectType.Commit) is byte[] commit
            && GitObjectParser.ReadCommitTreeId(commit) is string treeId
            && database.ReadContentOrNull(treeId, GitObjectType.Tree) is not null)
        {
            return Flatten(database, treeId);
        }

        return files;
    }

    /// <summary>Flattens a tree, descending into every subtree.</summary>
    /// <param name="database">The object database holding the tree.</param>
    /// <param name="treeId">The tree's id.</param>
    /// <returns>Each path ('/'-separated, relative to the tree) and its mode and blob id.</returns>
    /// <exception cref="InvalidDataException">A tree is missing or malformed, or stands for more entries than a repository has.</exception>
    public static IReadOnlyDictionary<string, GitTreeFile> Flatten(GitObjectDatabase database, string treeId)
    {
        ArgumentNullException.ThrowIfNull(database);
        Dictionary<string, GitTreeFile> files = new(StringComparer.Ordinal);
        int entryCount = 0;
        AddTree(database, treeId, string.Empty, files, [], depth: 0, ref entryCount);
        return files;
    }

    private static IReadOnlyList<GitTreeEntry> ReadTree(GitObjectDatabase database, string treeId, Dictionary<string, IReadOnlyList<GitTreeEntry>> trees)
    {
        if (!trees.TryGetValue(treeId, out IReadOnlyList<GitTreeEntry>? entries))
        {
            entries = GitObjectParser.ParseTree(database.ReadContent(treeId, GitObjectType.Tree));
            trees[treeId] = entries;
        }

        return entries;
    }

    private static void AddTree(
        GitObjectDatabase database, string treeId, string prefix, Dictionary<string, GitTreeFile> files, Dictionary<string, IReadOnlyList<GitTreeEntry>> trees, int depth, ref int entryCount)
    {
        IReadOnlyList<GitTreeEntry> entries = ReadTree(database, treeId, trees);
        entryCount += entries.Count;
        if (entryCount > MaximumEntryCount || depth > MaximumDepth)
        {
            throw new InvalidDataException("A git tree stands for more entries than a repository has.");
        }

        foreach (GitTreeEntry entry in entries)
        {
            string path = prefix + entry.Name;
            if (path.Length > MaximumPathLength)
            {
                throw new InvalidDataException("A git tree holds a path no working tree has.");
            }

            if (entry.Mode == DirectoryMode)
            {
                AddTree(database, entry.Id, path + "/", files, trees, depth + 1, ref entryCount);
            }
            else
            {
                files[path] = new GitTreeFile(entry.Mode, entry.Id);
            }
        }
    }
}
