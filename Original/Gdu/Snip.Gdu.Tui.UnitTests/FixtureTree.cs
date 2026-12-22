using Snip.Gdu.Scanner;
using Snip.Gdu.Tui.Loading;

namespace Snip.Gdu.Tui;

/// <summary>
/// An in-memory disk for the UI's tests, scanned by the real scanner: under /work, t/a/b/two.json (5000 bytes),
/// t/a/one.txt (1000), t/big.bin (70000), t/link (to one.txt), t/empty and u/x (1). Disk usage equals the size.
/// </summary>
internal sealed class FixtureTree : IScanFileSystem
{
    public static readonly DateTimeOffset Modified = new(2026, 5, 5, 10, 20, 30, TimeSpan.Zero);

    private readonly Dictionary<string, ScanEntry> entries = new(StringComparer.Ordinal);

    public FixtureTree()
    {
        foreach (string directory in (string[])["/work/t", "/work/t/a", "/work/t/a/b", "/work/t/empty", "/work/u"])
        {
            Add(directory, ScanEntryKind.Directory, 0);
        }

        Add("/work/t/a/one.txt", ScanEntryKind.RegularFile, 1000);
        Add("/work/t/a/b/two.json", ScanEntryKind.RegularFile, 5000);
        Add("/work/t/big.bin", ScanEntryKind.RegularFile, 70000);
        Add("/work/t/link", ScanEntryKind.SymbolicLink, 9);
        Add("/work/u/x", ScanEntryKind.RegularFile, 1);
    }

    public bool IsWindows => false;

    public char DirectorySeparator => '/';

    public static DiskItem Scan(params string[] paths) => new FixtureTree().ScanWith(IncludeEverythingScanFilter.Instance, paths).Root!;

    public static ScanTreeLoad Load(params string[] paths) =>
        new(filter => new FixtureTree().ScanWith(filter, paths), IncludeEverythingScanFilter.Instance, paths);

    public ScanOutcome ScanWith(IScanFilter filter, params string[] paths) =>
        new DirectoryScanner(this, filter, new ScanOptions { Sequential = true }).ScanAsync(paths, CancellationToken.None).GetAwaiter().GetResult();

    public string GetFullPath(string path) => path;

    public ScanEntry? GetEntry(string fullPath) => entries.GetValueOrDefault(fullPath);

    public ScanEntry? GetLinkTarget(string fullPath) => null;

    public string? ReadLinkText(string fullPath) => fullPath == "/work/t/link" ? "a/one.txt" : null;

    public IReadOnlyList<ScanEntry> ReadDirectory(string fullPath) =>
        [.. entries.Values.Where(entry => entry.FullPath == $"{fullPath}/{entry.Name}")];

    public IReadOnlyList<string> GetMountPoints() => [];

    private void Add(string path, ScanEntryKind kind, long size) =>
        entries[path] = new ScanEntry(path[(path.LastIndexOf('/') + 1)..], path, kind, size, size, Modified);
}
