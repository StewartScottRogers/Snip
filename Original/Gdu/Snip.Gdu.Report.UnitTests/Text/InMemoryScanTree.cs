using Snip.Gdu.Analysis;
using Snip.Gdu.Scanner;

namespace Snip.Gdu.Report.Text;

/// <summary>Builds scanned trees for the tests: a hand-written in-memory file-system seam ('/'-separated, disk usage equal to apparent size as gdu measured on Windows, directories of 0 bytes) scanned by the real scanner.</summary>
internal sealed class InMemoryScanTree : IScanFileSystem
{
    private static readonly DateTimeOffset Epoch = new(2020, 5, 5, 0, 0, 0, TimeSpan.Zero);

    private readonly Dictionary<string, ScanEntry> _entries = new(StringComparer.Ordinal) { ["/"] = Directory("/") };

    private readonly Dictionary<string, string> _links = new(StringComparer.Ordinal);

    public bool IsWindows => false;

    public char DirectorySeparator => '/';

    /// <summary>Gets Gdu.md's fixture t, under /work: a/one.txt 1000, a/b/two.json 5000, c/x.yaml 1, .h/h.txt 300.</summary>
    public static InMemoryScanTree FixtureT() => new InMemoryScanTree()
        .AddFile("/work/t/a/one.txt", 1000)
        .AddFile("/work/t/a/b/two.json", 5000)
        .AddFile("/work/t/c/x.yaml", 1)
        .AddFile("/work/t/.h/h.txt", 300);

    /// <summary>Scans paths of a tree, selects the listing for them and formats it.</summary>
    public static Task<string> FormatAsync(InMemoryScanTree tree, ListingOptions listingOptions, TextListingOptions textOptions, params string[] paths) =>
        FormatAsync(tree, IncludeEverythingScanFilter.Instance, listingOptions, textOptions, paths);

    /// <summary>Scans paths of a tree through a filter, selects the listing for them and formats it.</summary>
    public static async Task<string> FormatAsync(InMemoryScanTree tree, IScanFilter filter, ListingOptions listingOptions, TextListingOptions textOptions, params string[] paths)
    {
        ScanOutcome outcome = await new DirectoryScanner(tree, filter, new ScanOptions { Sequential = true }).ScanAsync(paths, CancellationToken.None);
        DiskListing listing = DiskListingSelector.Select(outcome.Root!, listingOptions with { DirectorySeparator = '/' });
        return string.Concat(TextListingFormatter.FormatLines(listing, textOptions));
    }

    public InMemoryScanTree AddFile(string fullPath, long size)
    {
        AddParents(fullPath);
        _entries[fullPath] = new ScanEntry(NameOf(fullPath), fullPath, ScanEntryKind.RegularFile, size, size, Epoch);
        return this;
    }

    /// <summary>Lays what is already at a path, and below it, on a device.</summary>
    public InMemoryScanTree LayOnDevice(string fullPath, ulong device)
    {
        foreach (ScanEntry entry in _entries.Values.Where(entry => entry.FullPath == fullPath || entry.FullPath.StartsWith(fullPath + "/", StringComparison.Ordinal)).ToArray())
        {
            _entries[entry.FullPath] = entry with { Device = device };
        }

        return this;
    }

    /// <summary>Adds one link to a file that has several, named by its inode.</summary>
    public InMemoryScanTree AddHardLink(string fullPath, long size, ulong inode)
    {
        AddFile(fullPath, size);
        _entries[fullPath] = _entries[fullPath] with { Inode = inode, Device = 1, LinkCount = 2 };
        return this;
    }

    /// <summary>Adds a symbolic link holding the text given, its apparent size that text's length as on Linux.</summary>
    public InMemoryScanTree AddLink(string fullPath, string text)
    {
        AddParents(fullPath);
        _links[fullPath] = text;
        _entries[fullPath] = new ScanEntry(NameOf(fullPath), fullPath, ScanEntryKind.SymbolicLink, text.Length, 0, Epoch);
        return this;
    }

    public InMemoryScanTree AddDirectory(string fullPath)
    {
        AddParents(fullPath);
        _entries[fullPath] = Directory(fullPath);
        return this;
    }

    public string GetFullPath(string path) => path.StartsWith('/') ? path : "/work/" + path;

    public ScanEntry? GetEntry(string fullPath) => _entries.GetValueOrDefault(fullPath);

    public ScanEntry? GetLinkTarget(string fullPath) => null;

    public string? ReadLinkText(string fullPath) => _links.GetValueOrDefault(fullPath);

    public IReadOnlyList<ScanEntry> ReadDirectory(string fullPath) =>
        [.. _entries.Values.Where(entry => entry.FullPath != "/" && ParentOf(entry.FullPath) == fullPath)];

    public IReadOnlyList<string> GetMountPoints() => [];

    private static string ParentOf(string fullPath)
    {
        int last = fullPath.LastIndexOf('/');
        return last == 0 ? "/" : fullPath[..last];
    }

    private static string NameOf(string fullPath) => fullPath[(fullPath.LastIndexOf('/') + 1)..];

    private static ScanEntry Directory(string fullPath) => new(NameOf(fullPath), fullPath, ScanEntryKind.Directory, 0, 0, Epoch);

    private void AddParents(string fullPath)
    {
        for (string parent = ParentOf(fullPath); parent != "/"; parent = ParentOf(parent))
        {
            _entries.TryAdd(parent, Directory(parent));
        }
    }
}
