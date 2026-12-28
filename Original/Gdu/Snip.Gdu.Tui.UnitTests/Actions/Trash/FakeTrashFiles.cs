namespace Snip.Gdu.Tui.Actions.Trash;

/// <summary>
/// An in-memory disk for the FreeDesktop trash, with a home directory, <c>/work/t/big.bin</c> and nothing else. It
/// records what was changed, and fails what it is told to.
/// </summary>
internal sealed class FakeTrashFiles : ITrashFiles
{
    public const int NoEntry = 2;
    public const int Exists = 17;
    public const int OtherDevice = 18;
    public const int Denied = 13;

    private static readonly Dictionary<int, string> Reasons = new()
    {
        [NoEntry] = "no such file or directory",
        [Denied] = "permission denied",
        [Exists] = "file exists",
        [20] = "not a directory",
        [22] = "invalid argument",
    };

    public SortedDictionary<string, TrashEntry> Entries { get; } = new(StringComparer.Ordinal)
    {
        ["/home"] = new(TrashEntryType.Directory, 493),
        ["/home/u"] = new(TrashEntryType.Directory, 493),
        ["/work"] = new(TrashEntryType.Directory, 493),
        ["/work/t"] = new(TrashEntryType.Directory, 493),
        ["/work/t/big.bin"] = new(TrashEntryType.File, 420),
    };

    /// <summary>The errors calls give, by the call's name and path, as <c>rename /work/t/big.bin</c>.</summary>
    public Dictionary<string, int> Failures { get; } = [];

    public Dictionary<string, string> Contents { get; } = [];

    public List<string> Changes { get; } = [];

    /// <summary>Run with each change before it is made.</summary>
    public Action<string> BeforeChange { get; set; } = _ => { };

    public int FindDirectory(string path, out bool isDirectory)
    {
        isDirectory = Entries.GetValueOrDefault(path) is { Type: TrashEntryType.Directory };
        return Failures.GetValueOrDefault("stat " + path, Entries.ContainsKey(path) ? 0 : NoEntry);
    }

    public int Look(string path, out TrashEntry entry)
    {
        entry = Entries.GetValueOrDefault(path) ?? new TrashEntry(TrashEntryType.File, 0);
        return Failures.GetValueOrDefault("lstat " + path, Entries.ContainsKey(path) ? 0 : NoEntry);
    }

    public int MakeDirectory(string path, int permissions) =>
        Change("mkdir " + path, Entries.ContainsKey(path) ? Exists : 0, () => Entries[path] = new(TrashEntryType.Directory, permissions));

    public int CreateFile(string path, byte[] content) => Change("create " + path, Entries.ContainsKey(path) ? Exists : 0, () =>
    {
        Entries[path] = new(TrashEntryType.File, 384);
        Contents[path] = System.Text.Encoding.UTF8.GetString(content);
    });

    public int Rename(string from, string to) => Change("rename " + from, Entries.ContainsKey(from) ? 0 : NoEntry, () =>
    {
        foreach (string path in Under(from).Append(from).ToArray())
        {
            Entries[to + path[from.Length..]] = Entries[path];
            Entries.Remove(path);
        }
    });

    public int CopyFile(string from, string to, int permissions) =>
        Change("copy " + from, Entries.ContainsKey(to) ? Exists : 0, () => Entries[to] = new(TrashEntryType.File, permissions));

    public int CopyLink(string from, string to) =>
        Change("symlink " + from, Entries.ContainsKey(to) ? Exists : 0, () => Entries[to] = Entries[from]);

    public int ListNames(string directory, out IReadOnlyList<string> names)
    {
        names = [.. Under(directory).Select(path => path[(directory.Length + 1)..]).Where(name => !name.Contains('/'))];
        return Failures.GetValueOrDefault("list " + directory);
    }

    public int Remove(string path, bool isDirectory) =>
        Change("remove " + path, Entries.ContainsKey(path) ? 0 : NoEntry, () => Entries.Remove(path));

    public string Reason(int error) => Reasons.GetValueOrDefault(error, $"error {error}");

    private IEnumerable<string> Under(string directory) => Entries.Keys.Where(path => path.StartsWith(directory + "/", StringComparison.Ordinal));

    private int Change(string call, int error, Action change)
    {
        BeforeChange(call);
        int result = Failures.GetValueOrDefault(call, error);
        if (result == 0)
        {
            change();
            Changes.Add(call);
        }

        return result;
    }
}
