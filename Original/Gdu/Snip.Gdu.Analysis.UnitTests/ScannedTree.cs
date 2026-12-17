using Snip.Gdu.Scanner;

namespace Snip.Gdu.Analysis;

/// <summary>Builds scanned trees for the tests: a hand-written in-memory file-system seam ('/'-separated, disk usage equal to apparent size as gdu measured on Windows, directories of 0 bytes) scanned by the real scanner.</summary>
internal sealed class ScannedTree : IScanFileSystem
{
    private static readonly DateTimeOffset Epoch = new(2020, 5, 5, 0, 0, 0, TimeSpan.Zero);

    private readonly Dictionary<string, ScanEntry> _entries = new(StringComparer.Ordinal) { ["/"] = Directory("/") };

    public bool IsWindows => false;

    public char DirectorySeparator => '/';

    /// <summary>Gets Gdu.md's fixture t, under /work: a/one.txt 1000, a/b/two.json 5000, c/x.yaml 1, .h/h.txt 300.</summary>
    public static ScannedTree FixtureT() => new ScannedTree()
        .AddFile("/work/t/a/one.txt", 1000)
        .AddFile("/work/t/a/b/two.json", 5000)
        .AddFile("/work/t/c/x.yaml", 1)
        .AddFile("/work/t/.h/h.txt", 300);

    public static async Task<DiskItem> ScanAsync(ScannedTree tree, params string[] paths)
    {
        ScanOutcome outcome = await new DirectoryScanner(tree, IncludeEverythingScanFilter.Instance, new ScanOptions { Sequential = true }).ScanAsync(paths, CancellationToken.None);
        return outcome.Root!;
    }

    public ScannedTree AddFile(string fullPath, long size, DateTimeOffset? modified = null, long? diskUsage = null)
    {
        AddParents(fullPath);
        _entries[fullPath] = new ScanEntry(NameOf(fullPath), fullPath, ScanEntryKind.RegularFile, size, diskUsage ?? size, modified ?? Epoch);
        return this;
    }

    public ScannedTree AddDirectory(string fullPath)
    {
        AddParents(fullPath);
        _entries[fullPath] = Directory(fullPath);
        return this;
    }

    public string GetFullPath(string path) => path.StartsWith('/') ? path : "/work/" + path;

    public ScanEntry? GetEntry(string fullPath) => _entries.GetValueOrDefault(fullPath);

    public ScanEntry? GetLinkTarget(string fullPath) => null;

    public IReadOnlyList<ScanEntry> ReadDirectory(string fullPath) =>
        [.. _entries.Values.Where(entry => entry.FullPath != "/" && ParentOf(entry.FullPath) == fullPath)];

    public IReadOnlyList<string> GetMountPoints() => [];

    private void AddParents(string fullPath)
    {
        for (string parent = ParentOf(fullPath); parent != "/"; parent = ParentOf(parent))
        {
            _entries.TryAdd(parent, Directory(parent));
        }
    }

    private static string ParentOf(string fullPath)
    {
        int last = fullPath.LastIndexOf('/');
        return last == 0 ? "/" : fullPath[..last];
    }

    private static string NameOf(string fullPath) => fullPath[(fullPath.LastIndexOf('/') + 1)..];

    private static ScanEntry Directory(string fullPath) => new(NameOf(fullPath), fullPath, ScanEntryKind.Directory, 0, 0, Epoch);
}
