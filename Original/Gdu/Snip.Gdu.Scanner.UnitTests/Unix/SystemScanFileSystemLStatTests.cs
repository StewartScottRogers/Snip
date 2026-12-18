namespace Snip.Gdu.Scanner.Unix;

/// <summary>How <see cref="SystemScanFileSystem"/> uses an entry's <c>lstat</c>, through a fake reader, on every system.</summary>
[TestClass]
public sealed class SystemScanFileSystemLStatTests
{
    private string _directory = "";

    [TestInitialize]
    public void CreateTree()
    {
        _directory = Directory.CreateTempSubdirectory("snip-gdu-lstat-").FullName;
        Directory.CreateDirectory(Path.Join(_directory, "t", "sub"));
        File.WriteAllBytes(Path.Join(_directory, "t", "file"), new byte[5000]);
        File.WriteAllBytes(Path.Join(_directory, "t", "sub", "hard"), new byte[5000]);
        File.WriteAllBytes(Path.Join(_directory, "t", "sparse"), new byte[700]);
    }

    [TestCleanup]
    public void DeleteTree() => Directory.Delete(_directory, recursive: true);

    [TestMethod]
    public void ReadDirectory_WithLStat_TakesDiskUsageFromBlocksAndKeepsDeviceInodeAndLinks()
    {
        FakeUnixFileStatusReader statuses = new FakeUnixFileStatusReader()
            .Add(PathOf("file"), new UnixFileStatus(70, 23, 2, 5000, 16))
            .Add(PathOf("sub"), new UnixFileStatus(70, 20, 3, 12288, 24));
        SystemScanFileSystem disk = new(windows: false, statuses);

        ScanEntry[] entries = [.. disk.ReadDirectory(Path.Join(_directory, "t")).OrderBy(entry => entry.Name, StringComparer.Ordinal)];

        Assert.AreEqual("file:5000:8192:70:23:2 sparse:700:4096:::1 sub:0:12288:70:20:3", Describe(entries));
    }

    [TestMethod]
    public async Task ScanAsync_TwoHardLinksToOneFile_CountsItsSizeOnceAndFlagsBoth()
    {
        UnixFileStatus shared = new(70, 23, 2, 5000, 16);
        FakeUnixFileStatusReader statuses = new FakeUnixFileStatusReader()
            .Add(PathOf("file"), shared)
            .Add(PathOf("sub", "hard"), shared)
            .Add(PathOf("sparse"), new UnixFileStatus(70, 24, 1, 700, 0))
            .Add(PathOf("sub"), new UnixFileStatus(70, 20, 2, 4096, 8))
            .Add(PathOf(), new UnixFileStatus(70, 19, 3, 4096, 8));
        DirectoryScanner scanner = new(new SystemScanFileSystem(windows: false, statuses), new IncludeEverythingScanFilter(), new ScanOptions { Sequential = true });

        ScanOutcome outcome = await scanner.ScanAsync([PathOf()], CancellationToken.None);

        DiskDirectory root = (DiskDirectory)outcome.Root!;
        DiskFile file = (DiskFile)root.Children[0];
        DiskFile hard = (DiskFile)((DiskDirectory)root.Children[2]).Children[0];
        Assert.AreEqual(DiskItemFlag.HardLink, file.Flag);
        Assert.AreEqual(DiskItemFlag.HardLink, hard.Flag);
        Assert.AreEqual(5000 + 700, root.ApparentSize);
        Assert.AreEqual(4096 + 8192 + 0 + 4096, root.DiskUsage);
    }

    private static string Describe(IEnumerable<ScanEntry> entries) =>
        string.Join(' ', entries.Select(entry => $"{entry.Name}:{entry.ApparentSize}:{entry.DiskUsage}:{entry.Device}:{entry.Inode}:{entry.LinkCount}"));

    private string PathOf(params string[] names) => Path.Join([_directory, "t", .. names]);
}
