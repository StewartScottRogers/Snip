namespace Snip.Gdu.Tui.Actions.Deletion;

/// <summary>An in-memory disk with the entries of <see cref="FixtureTree"/>, whose link leads to /outside. It records what was changed.</summary>
internal sealed class FakeDeletionFiles : IDeletionFiles
{
    private readonly Lock changing = new();

    public SortedDictionary<string, DiskEntryKind> Entries { get; } = new(StringComparer.Ordinal)
    {
        ["/outside"] = DiskEntryKind.Directory,
        ["/outside/precious"] = DiskEntryKind.File,
        ["/work/t"] = DiskEntryKind.Directory,
        ["/work/t/a"] = DiskEntryKind.Directory,
        ["/work/t/a/b"] = DiskEntryKind.Directory,
        ["/work/t/a/b/two.json"] = DiskEntryKind.File,
        ["/work/t/a/one.txt"] = DiskEntryKind.File,
        ["/work/t/big.bin"] = DiskEntryKind.File,
        ["/work/t/empty"] = DiskEntryKind.Directory,
        ["/work/t/link"] = DiskEntryKind.Link,
        ["/work/u"] = DiskEntryKind.Directory,
        ["/work/u/x"] = DiskEntryKind.File,
    };

    /// <summary>Why entries cannot be deleted, listed, looked at or truncated, by path.</summary>
    public Dictionary<string, string> Failures { get; } = [];

    /// <summary>Why files cannot be looked at, by path.</summary>
    public Dictionary<string, string> LookFailures { get; } = [];

    /// <summary>Run with the path before each entry is deleted.</summary>
    public Action<string>? BeforeChange { get; set; }

    /// <summary>Run after each entry is deleted.</summary>
    public Action? AfterChange { get; set; }

    /// <summary>The changes made, in order.</summary>
    public List<string> Changes { get; } = [];

    public bool IsWindows { get; init; }

    public char DirectorySeparator => '/';

    public DiskEntryKind KindOf(string path)
    {
        lock (changing)
        {
            return Entries.GetValueOrDefault(path);
        }
    }

    public IReadOnlyList<string> ListNames(string directory, out string? failure)
    {
        lock (changing)
        {
            failure = Failures.GetValueOrDefault("list " + directory);
            return failure is null ? [.. NamesIn(directory)] : [];
        }
    }

    public string? DeleteEntry(string path, bool isDirectory)
    {
        lock (changing)
        {
            if (Failures.TryGetValue(path, out string? failure))
            {
                return failure;
            }

            if (isDirectory && NamesIn(path).Any())
            {
                return "directory not empty";
            }

            BeforeChange?.Invoke(path);
            Entries.Remove(path);
            Changes.Add("delete " + path);
            AfterChange?.Invoke();
            return null;
        }
    }

    public string? LookAt(string path) => LookFailures.GetValueOrDefault(path);

    public string? Truncate(string path)
    {
        if (Failures.TryGetValue(path, out string? failure))
        {
            return failure;
        }

        Changes.Add("truncate " + path);
        return null;
    }

    private IEnumerable<string> NamesIn(string directory) =>
        Entries.Keys.Where(path => path.StartsWith(directory + "/", StringComparison.Ordinal))
            .Select(path => path[(directory.Length + 1)..])
            .Where(name => !name.Contains('/'));
}
