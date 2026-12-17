namespace Snip.Eza.Git.Objects;

/// <summary>Reads HEAD and resolves refs through loose ref files and then packed-refs.</summary>
public static class GitReferenceReader
{
    private const string SymbolicPrefix = "ref:";
    private const string BranchPrefix = "refs/heads/";
    private const int MaximumSymbolicDepth = 5;

    /// <summary>Reads the repository's HEAD: the branch it names and that branch's commit, or a detached commit id.</summary>
    /// <param name="location">The repository.</param>
    /// <returns>The head.</returns>
    public static GitHead ReadHead(GitRepositoryLocation location)
    {
        ArgumentNullException.ThrowIfNull(location);
        string head = File.ReadAllText(Path.Combine(location.GitDirectory, "HEAD")).Trim();
        if (!head.StartsWith(SymbolicPrefix, StringComparison.Ordinal))
        {
            return new GitHead(null, head);
        }

        string referenceName = head[SymbolicPrefix.Length..].Trim();
        string branchName = referenceName.StartsWith(BranchPrefix, StringComparison.Ordinal)
            ? referenceName[BranchPrefix.Length..]
            : referenceName;
        return new GitHead(branchName, Resolve(location, referenceName));
    }

    /// <summary>Resolves a ref name such as "refs/heads/main" to an object id, following symbolic refs; <see langword="null"/> when the ref does not exist.</summary>
    /// <param name="location">The repository.</param>
    /// <param name="referenceName">The full ref name.</param>
    /// <returns>The object id the ref holds, or <see langword="null"/>.</returns>
    /// <exception cref="InvalidDataException">Symbolic refs point at each other more deeply than git allows.</exception>
    public static string? Resolve(GitRepositoryLocation location, string referenceName)
    {
        ArgumentNullException.ThrowIfNull(location);
        ArgumentNullException.ThrowIfNull(referenceName);
        for (int depth = 0; depth < MaximumSymbolicDepth; depth++)
        {
            string? value = ReadLooseReference(location, referenceName) ?? ReadPackedReference(location, referenceName);
            if (value is null || !value.StartsWith(SymbolicPrefix, StringComparison.Ordinal))
            {
                return value;
            }

            referenceName = value[SymbolicPrefix.Length..].Trim();
        }

        throw new InvalidDataException($"Symbolic refs nest deeper than {MaximumSymbolicDepth} at '{referenceName}'.");
    }

    private static string? ReadLooseReference(GitRepositoryLocation location, string referenceName)
    {
        foreach (string directory in new[] { location.GitDirectory, location.CommonDirectory })
        {
            string path = Path.Combine(directory, referenceName);
            if (File.Exists(path))
            {
                return File.ReadAllText(path).Trim();
            }
        }

        return null;
    }

    private static string? ReadPackedReference(GitRepositoryLocation location, string referenceName)
    {
        string path = Path.Combine(location.CommonDirectory, "packed-refs");
        if (!File.Exists(path))
        {
            return null;
        }

        foreach (string line in File.ReadLines(path))
        {
            string[] fields = line.Split(' ');
            if (fields.Length == 2 && fields[1] == referenceName)
            {
                return fields[0];
            }
        }

        return null;
    }
}
