namespace Snip.Bat.Decorations.Changes;

/// <summary>
/// Reads a file's Git change markers as bat 0.27.0's <c>get_git_diff</c> does: the working file against its
/// blob in the index, diffed without context, each hunk marking the lines it touches.
/// </summary>
public static class GitLineChanges
{
    private const int BinaryProbeBytes = 8000;

    /// <summary>
    /// Reads the changes of one file.
    /// </summary>
    /// <param name="filePath">The file's path.</param>
    /// <param name="files">The file-system seam.</param>
    /// <returns>
    /// Each changed line's number (from 1) and change; empty when the file is in a repository but unchanged,
    /// untracked or binary; <see langword="null"/> when it is in no repository or the repository cannot be read.
    /// </returns>
    public static IReadOnlyDictionary<int, LineChange>? Read(string filePath, IGitRepositoryFiles files)
    {
        ArgumentNullException.ThrowIfNull(files);
        try
        {
            return ReadFromRepository(Path.GetFullPath(filePath), files);
        }
        catch (Exception exception) when (exception is InvalidDataException or IOException or UnauthorizedAccessException or ArgumentException) // The last for a NUL in a path a .git file names.
        {
            return null;
        }
    }

    /// <summary>
    /// Marks the lines a list of hunks touches, as bat's <c>get_git_diff</c> does.
    /// </summary>
    /// <param name="hunks">The hunks of a diff without context.</param>
    /// <returns>Each changed line's number (from 1) and change.</returns>
    public static IReadOnlyDictionary<int, LineChange> FromHunks(IEnumerable<DiffHunk> hunks)
    {
        ArgumentNullException.ThrowIfNull(hunks);
        Dictionary<int, LineChange> changes = [];
        foreach (DiffHunk hunk in hunks)
        {
            if (hunk.OldLines == 0)
            {
                MarkSection(changes, hunk.NewStart, hunk.NewStart + hunk.NewLines - 1, LineChange.Added);
            }
            else if (hunk.NewLines == 0)
            {
                MarkSection(changes, Math.Max(hunk.NewStart, 1), Math.Max(hunk.NewStart, 1), hunk.NewStart == 0 ? LineChange.RemovedAbove : LineChange.RemovedBelow);
            }
            else
            {
                MarkSection(changes, hunk.NewStart, hunk.NewStart + hunk.NewLines - 1, LineChange.Modified);
            }
        }

        return changes;
    }

    /// <summary>
    /// Compares two versions of a file's bytes, as libgit2 compares the index blob with the working file:
    /// binary content (a NUL byte in the first 8,000) has no line changes, and lines compare without
    /// their <c>\n</c> or <c>\r\n</c> ending.
    /// </summary>
    /// <param name="indexed">The blob in the index.</param>
    /// <param name="working">The working file.</param>
    /// <returns>Each changed line's number (from 1) and change.</returns>
    public static IReadOnlyDictionary<int, LineChange> Compare(byte[] indexed, byte[] working)
    {
        ArgumentNullException.ThrowIfNull(indexed);
        ArgumentNullException.ThrowIfNull(working);
        return IsBinary(indexed) || IsBinary(working)
            ? new Dictionary<int, LineChange>()
            : FromHunks(LineDiff.Compare(Lines(indexed), Lines(working)));
    }

    private static IReadOnlyDictionary<int, LineChange>? ReadFromRepository(string fullPath, IGitRepositoryFiles files)
    {
        GitRepositoryLocation? repository = files.FileExists(fullPath)
            ? GitRepositoryLocator.Find(Path.GetDirectoryName(fullPath)!, files)
            : null;
        if (repository is null)
        {
            return null;
        }

        string indexPath = Path.Combine(repository.GitDirectory, "index");
        IReadOnlyDictionary<string, string> index = files.FileExists(indexPath)
            ? GitIndex.ReadEntries(files.ReadAllBytes(indexPath))
            : new Dictionary<string, string>();
        if (!index.TryGetValue(RelativePath(repository.WorkTree, fullPath), out string? objectId))
        {
            return new Dictionary<int, LineChange>();
        }

        byte[]? blob = new GitObjectStore(Path.Combine(repository.CommonDirectory, "objects"), files).ReadBlob(objectId);
        return blob is null ? null : Compare(blob, files.ReadAllBytes(fullPath));
    }

    private static string RelativePath(string workTree, string fullPath) =>
        Path.GetRelativePath(workTree, fullPath).Replace(Path.DirectorySeparatorChar, '/');

    private static void MarkSection(Dictionary<int, LineChange> changes, int first, int last, LineChange change)
    {
        for (int line = first; line <= last; line++)
        {
            changes[line] = change;
        }
    }

    private static bool IsBinary(byte[] content) => content.AsSpan(0, Math.Min(content.Length, BinaryProbeBytes)).Contains((byte)0);

    private static List<string> Lines(byte[] content)
    {
        List<string> lines = [];
        int start = 0;
        while (start < content.Length)
        {
            int newline = Array.IndexOf(content, (byte)'\n', start);
            int end = newline < 0 ? content.Length : newline;
            int length = end > start && content[end - 1] == (byte)'\r' && newline >= 0 ? end - start - 1 : end - start;
            lines.Add(System.Text.Encoding.Latin1.GetString(content, start, length));
            start = end + 1;
        }

        return lines;
    }
}
