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

        DiskUsageTotals.Compute(file);

        Assert.AreEqual(3, file.ApparentSize);
        Assert.AreEqual(1, file.ItemCount);
        Assert.IsFalse(file.IsRegular);
        Assert.AreEqual(DiskItemFlag.NotRegular, file.Flag);
    }

    [TestMethod]
    public void Compute_EmptyDirectoryWithItsOwnSize_KeepsItsOwnSize()
    {
        DiskDirectory directory = new("d", new ScanEntry("d", "/d", ScanEntryKind.Directory, 4096, 4096, default));

        DiskUsageTotals.Compute(directory);

        Assert.AreEqual(4096, directory.ApparentSize);
        Assert.AreEqual(4096, directory.DiskUsage);
    }
}
