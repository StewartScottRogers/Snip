using Snip.Gdu.Scanner.Filters;

namespace Snip.Gdu.Scanner;

[TestClass]
public sealed class ScanFindingsTests
{
    private static readonly ScanOptions Sequential = new() { Sequential = true };

    [TestMethod]
    public void Copy_BeforeTheScan_IsNothing() => Assert.IsNull(new ScanFindings().Copy());

    [TestMethod]
    public async Task Copy_DuringTheScan_HoldsTheRootsFilesAndItsFinishedDirectories()
    {
        ScanFindings findings = new();
        List<string> copies = [];
        CopyingFileSystem disk = new(Tree(), "/r/c", () => copies.Add(ScanTreeText.Describe(findings.Copy()!)));

        await ScanAsync(disk, findings, "/r");

        // The directory being read, and what follows it, are not in the copy yet.
        Assert.AreSequenceEqual(
            [
                " /r asize=60 dsize=120 items=6 mtime=1588636800",
                "  file asize=30 dsize=60 items=1 mtime=1588636800",
                "  a asize=30 dsize=60 items=4 mtime=1588636800",
                "   one asize=10 dsize=20 items=1 mtime=1588636800",
                "   b asize=20 dsize=40 items=2 mtime=1588636800",
                "    two asize=20 dsize=40 items=1 mtime=1588636800",
            ],
            copies.Single().Split('\n'));
    }

    [TestMethod]
    public async Task Copy_OnceTheWalkIsOver_IsNothing()
    {
        ScanFindings findings = new();

        await ScanAsync(Tree(), findings, "/r");

        Assert.IsNull(findings.Copy());
    }

    [TestMethod]
    public async Task Copy_Changed_LeavesTheScanAsItWouldBe()
    {
        ScanFindings findings = new();
        CopyingFileSystem disk = new(Tree(), "/r/c", () =>
        {
            DiskDirectory copy = findings.Copy()!;
            DiskDirectory a = copy.Children.OfType<DiskDirectory>().Single();
            a.Remove(a.Children[0]);
            copy.Remove(a);
        });

        DiskItem scanned = await ScanAsync(disk, findings, "/r");

        Assert.AreEqual(ScanTreeText.Describe(await ScanAsync(Tree(), null, "/r")), ScanTreeText.Describe(scanned));
    }

    [TestMethod]
    public async Task Copy_SeveralRoots_HoldsTheOneBeingScanned()
    {
        ScanFindings findings = new();
        List<string> names = [];
        CopyingFileSystem disk = new(Tree().AddDirectory("/s").AddDirectory("/s/d").AddFile("/s/x", 1), "/s/d", () =>
        {
            DiskDirectory copy = findings.Copy()!;
            names.Add($"{copy.FullPath}: {string.Join(' ', copy.Children.Select(child => child.FullPath))}");
        });

        await ScanAsync(disk, findings, "/r", "/s");

        Assert.AreEqual("/s: /s/x", names.Single());
    }

    [TestMethod]
    public async Task Copy_DirectoryTheTreeHides_IsNotInIt()
    {
        ScanFindings findings = new();
        List<string> names = [];
        InMemoryScanFileSystem tree = new InMemoryScanFileSystem().AddDirectory("/r").AddDirectory("/r/a").AddDirectory("/r/b").AddFile("/r/kept", 50).AddFile("/r/small", 1);
        CopyingFileSystem disk = new(tree, "/r/b", () => names.AddRange(findings.Copy()!.Children.Select(child => child.Name)));

        await new DirectoryScanner(disk, new MinimumSizeFilter(10), Sequential with { Findings = findings }).ScanAsync(["/r"], CancellationToken.None);

        Assert.AreSequenceEqual(["kept"], names);
    }

    [TestMethod]
    public async Task Copy_WhileAParallelScanRuns_NeverFailsAndLeavesItsTreeAlone()
    {
        InMemoryScanFileSystem tree = new InMemoryScanFileSystem().AddDirectory("/r");
        for (int directory = 0; directory < 200; directory++)
        {
            tree.AddDirectory($"/r/d{directory}").AddDirectory($"/r/d{directory}/e").AddFile($"/r/d{directory}/e/f", directory).AddFile($"/r/f{directory}", 1);
        }

        ScanFindings findings = new();
        Task<DiskItem> scan = Task.Run(() => ScanAsync(tree, findings, new ScanOptions(), "/r"));
        while (!scan.IsCompleted)
        {
            findings.Copy();
        }

        Assert.AreEqual(ScanTreeText.Describe(await ScanAsync(tree, null, "/r")), ScanTreeText.Describe(await scan));
    }

    private static InMemoryScanFileSystem Tree() => new InMemoryScanFileSystem()
        .AddDirectory("/r")
        .AddDirectory("/r/a")
        .AddDirectory("/r/a/b")
        .AddFile("/r/a/b/two", 20)
        .AddFile("/r/a/one", 10)
        .AddDirectory("/r/c")
        .AddFile("/r/file", 30);

    private static Task<DiskItem> ScanAsync(IScanFileSystem disk, ScanFindings? findings, params string[] roots) => ScanAsync(disk, findings, Sequential, roots);

    private static async Task<DiskItem> ScanAsync(IScanFileSystem disk, ScanFindings? findings, ScanOptions options, params string[] roots) =>
        (await new DirectoryScanner(disk, IncludeEverythingScanFilter.Instance, options with { Findings = findings }).ScanAsync(roots, CancellationToken.None)).Root!;

    /// <summary>Does something as one directory is read.</summary>
    private sealed class CopyingFileSystem(InMemoryScanFileSystem tree, string directory, Action onRead) : IScanFileSystem
    {
        public bool IsWindows => tree.IsWindows;

        public char DirectorySeparator => tree.DirectorySeparator;

        public string GetFullPath(string path) => tree.GetFullPath(path);

        public ScanEntry? GetEntry(string fullPath) => tree.GetEntry(fullPath);

        public ScanEntry? GetLinkTarget(string fullPath) => tree.GetLinkTarget(fullPath);

        public string? ReadLinkText(string fullPath) => tree.ReadLinkText(fullPath);

        public IReadOnlyList<ScanEntry> ReadDirectory(string fullPath)
        {
            if (fullPath == directory)
            {
                onRead();
            }

            return tree.ReadDirectory(fullPath);
        }

        public IReadOnlyList<string> GetMountPoints() => tree.GetMountPoints();
    }
}
