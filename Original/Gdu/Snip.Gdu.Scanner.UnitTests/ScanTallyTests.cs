using Snip.Gdu.Scanner.Filters;

namespace Snip.Gdu.Scanner;

[TestClass]
public sealed class ScanTallyTests
{
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task ScanAsync_Tally_CountsDirectoriesReadAndFilesKeptWithTheFilesUsageOnly(bool sequential)
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem()
            .AddDirectory("/r")
            .AddDirectory("/r/.hidden")
            .AddFile("/r/.hidden/h.txt", 1)
            .AddDirectory("/r/a")
            .AddFile("/r/a/kept.txt", 1000)
            .AddFile("/r/a/left-out.yaml", 5000)
            .AddDirectory("/r/denied")
            .MakeUnreadable("/r/denied", "Access is denied.");
        ScanTally tally = new();
        AllOfScanFilter filter = new([HiddenDirectoryFilter.Instance, new FileTypeFilter(["txt"], [])]);

        await new DirectoryScanner(disk, filter, new ScanOptions { Sequential = sequential, Tally = tally }).ScanAsync(["/r"], CancellationToken.None);

        Assert.AreEqual((4L, disk.GetEntry("/r/a/kept.txt")!.DiskUsage), (tally.ItemCount, tally.DiskUsage));
        Assert.IsTrue(tally.AddsUpTotals);
    }

    [TestMethod]
    public async Task ScanAsync_TallyOfSeveralRoots_StartsAgainAtEachRoot()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/one").AddFile("/one/f", 10).AddDirectory("/two");
        ScanTally tally = new();

        await new DirectoryScanner(disk, IncludeEverythingScanFilter.Instance, new ScanOptions { Tally = tally }).ScanAsync(["/one", "/two"], CancellationToken.None);

        Assert.AreEqual((1L, 0L), (tally.ItemCount, tally.DiskUsage));
    }

    [TestMethod]
    public void AddsUpTotals_BeforeAScan_IsFalse() => Assert.IsFalse(new ScanTally().AddsUpTotals);
}
