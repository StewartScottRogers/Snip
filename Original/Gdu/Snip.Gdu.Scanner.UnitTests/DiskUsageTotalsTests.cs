using Snip.Gdu.Scanner.Filters;

namespace Snip.Gdu.Scanner;

[TestClass]
public sealed class DiskUsageTotalsTests
{
    [TestMethod]
    public async Task Compute_HardLinkedFile_CountsItsSizeOnceAndFlagsEveryLink()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/r").AddDirectory("/r/a").AddDirectory("/r/b")
            .AddFile("/r/a/one", 100, inode: 5, links: 2).AddFile("/r/b/two", 100, inode: 5, links: 2).AddFile("/r/b/own", 10, inode: 6);

        ScanOutcome outcome = await new DirectoryScanner(disk, IncludeEverythingScanFilter.Instance, new ScanOptions()).ScanAsync(["/r"], CancellationToken.None);

        DiskDirectory root = (DiskDirectory)outcome.Root!;
        Assert.AreEqual(110, root.ApparentSize);
        Assert.AreEqual(220, root.DiskUsage);
        Assert.AreEqual(6, root.ItemCount);
        DiskFile two = (DiskFile)((DiskDirectory)root.Children[1]).Children[1];
        Assert.AreEqual(DiskItemFlag.HardLink, two.Flag);
        Assert.AreEqual(5UL, two.Inode);
        Assert.AreEqual(7UL, two.Device);
        Assert.AreEqual(DiskItemFlag.None, ((DiskDirectory)root.Children[1]).Children[0].Flag);
    }

    [TestMethod]
    public void Compute_FileRoot_LeavesItAsItIs()
    {
        DiskFile file = new("f", new ScanEntry("f", "/f", ScanEntryKind.Other, 3, 4096, default));

        DiskUsageTotals.Compute(file, filteringFiles: false);

        Assert.AreEqual(3, file.ApparentSize);
        Assert.AreEqual(1, file.ItemCount);
        Assert.IsFalse(file.IsRegular);
        Assert.AreEqual(DiskItemFlag.NotRegular, file.Flag);
    }

    [TestMethod]
    public void Compute_EmptyDirectoryWithItsOwnSize_KeepsItsOwnSize()
    {
        DiskDirectory directory = new("d", new ScanEntry("d", "/d", ScanEntryKind.Directory, 4096, 4096, default));

        DiskUsageTotals.Compute(directory, filteringFiles: false);

        Assert.AreEqual(4096, directory.ApparentSize);
        Assert.AreEqual(4096, directory.DiskUsage);
    }

    [TestMethod]
    public async Task Compute_TimeFilterEmptiesFixtureTsAB_GivesAGdusOnlyEmptyDirectoriesSize()
    {
        ScanOutcome outcome = await new DirectoryScanner(FixtureTOnWindows(), FileTimeFilter.Create("", "", "1d", "", Measured, TimeZoneInfo.Utc), new ScanOptions())
            .ScanAsync(["/t"], CancellationToken.None);

        DiskDirectory a = (DiskDirectory)((DiskDirectory)outcome.Root!).Children[1];
        Assert.AreEqual("a", a.Name);
        Assert.AreEqual(1024, a.ApparentSize);
        Assert.AreEqual(1, a.ItemCount);
        Assert.AreEqual(512, ((DiskDirectory)a.Children[0]).ApparentSize);
        Assert.AreEqual(0, a.DiskUsage);
    }

    [TestMethod]
    public async Task Compute_NoFileFilter_LeavesADirectoryOfEmptyDirectoriesTheirSizes()
    {
        ScanOutcome outcome = await new DirectoryScanner(FixtureTOnWindows().AddDirectory("/t/e").AddDirectory("/t/e/f"), IncludeEverythingScanFilter.Instance, new ScanOptions())
            .ScanAsync(["/t"], CancellationToken.None);

        DiskDirectory e = (DiskDirectory)((DiskDirectory)outcome.Root!).Children[3];
        Assert.AreEqual("e", e.Name);
        Assert.AreEqual(512, e.ApparentSize);
        Assert.AreEqual(2, e.ItemCount);
    }

    [TestMethod]
    public async Task Compute_FileFilterKeepsADeeperFile_DoesNotCountItsDirectoryAsEmpty()
    {
        ScanOutcome outcome = await new DirectoryScanner(FixtureTOnWindows(), new FileTypeFilter(["json"], []), new ScanOptions())
            .ScanAsync(["/t"], CancellationToken.None);

        DiskDirectory a = (DiskDirectory)((DiskDirectory)outcome.Root!).Children[1];
        Assert.AreEqual(5000, a.ApparentSize);
        Assert.AreEqual(3, a.ItemCount);
    }

    [TestMethod]
    public void Compute_VeryDeepTree_NeedsNoStackForItsDepth()
    {
        const int Levels = 20000;
        ScanEntry entry = new("d", "/d", ScanEntryKind.Directory, 0, 0, Measured);
        DiskItem root = new DiskFile("f", entry with { Kind = ScanEntryKind.RegularFile, ApparentSize = 7 });
        for (int level = 0; level < Levels; level++)
        {
            DiskDirectory holder = new("d", entry);
            holder.Add(root);
            root = holder;
        }

        Thread thread = new(() => DiskUsageTotals.Compute(root, filteringFiles: false), 256 * 1024);
        thread.Start();
        thread.Join();

        Assert.AreEqual(Levels + 1, root.ItemCount);
        Assert.AreEqual(7, root.ApparentSize);
    }

    private static readonly DateTimeOffset Measured = new(2026, 12, 17, 12, 30, 12, TimeSpan.Zero);

    // Fixture t with Windows's directory entry size of 0, so an emptied directory takes gdu's 512.
    private static InMemoryScanFileSystem FixtureTOnWindows() => new InMemoryScanFileSystem()
        .AddDirectory("/t").AddDirectory("/t/a").AddDirectory("/t/a/b").AddDirectory("/t/c").AddDirectory("/t/.h")
        .AddFile("/t/a/one.txt", 1000, DateTimeOffset.FromUnixTimeSeconds(1609581845))
        .AddFile("/t/a/b/two.json", 5000, DateTimeOffset.FromUnixTimeSeconds(1641117845))
        .AddFile("/t/c/x.yaml", 1, DateTimeOffset.FromUnixTimeSeconds(1588662000))
        .AddFile("/t/.h/h.txt", 300, DateTimeOffset.FromUnixTimeSeconds(1588662000));
}
