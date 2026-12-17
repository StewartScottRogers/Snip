namespace Snip.Eza.Git.Objects;

/// <summary>Flattens a tree into every non-directory path under it, with its mode and blob id.</summary>
public static class GitTreeFlattener
{
    private const int DirectoryMode = 0x4000;

    /// <summary>Flattens the tree of HEAD's commit; empty when HEAD's branch is unborn.</summary>
    /// <param name="location">The repository.</param>
    /// <returns>Each path ('/'-separated, relative to the work tree) and its mode and blob id.</returns>
    public static IReadOnlyDictionary<string, GitTreeFile> FlattenHead(GitRepositoryLocation location)
    {
        GitHead head = GitReferenceReader.ReadHead(location);
        if (head.CommitId is null)
        {
            return new Dictionary<string, GitTreeFile>(StringComparer.Ordinal);
        }

        GitObjectDatabase database = GitObjectDatabase.Open(location);
        string treeId = GitObjectParser.ReadCommitTreeId(database.ReadContent(head.CommitId, GitObjectType.Commit));
        return Flatten(database, treeId);
    }

    /// <summary>Flattens a tree, descending into every subtree.</summary>
    /// <param name="database">The object database holding the tree.</param>
    /// <param name="treeId">The tree's id.</param>
    /// <returns>Each path ('/'-separated, relative to the tree) and its mode and blob id.</returns>
    public static IReadOnlyDictionary<string, GitTreeFile> Flatten(GitObjectDatabase database, string treeId)
    {
        ArgumentNullException.ThrowIfNull(database);
        Dictionary<string, GitTreeFile> files = new(StringComparer.Ordinal);
        AddTree(database, treeId, string.Empty, files);
        return files;
    }

    private static void AddTree(GitObjectDatabase database, string treeId, string prefix, Dictionary<string, GitTreeFile> files)
    {
        foreach (GitTreeEntry entry in GitObjectParser.ParseTree(database.ReadContent(treeId, GitObjectType.Tree)))
        {
            string path = prefix + entry.Name;
            if (entry.Mode == DirectoryMode)
            {
                AddTree(database, entry.Id, path + "/", files);
            }
            else
            {
                files[path] = new GitTreeFile(entry.Mode, entry.Id);
            }
        }
    }
}
