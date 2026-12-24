using Snip.Gdu.Scanner;

namespace Snip.Gdu.Tui.Loading;

[TestClass]
public sealed class ScanProgressFilterTests
{
    [TestMethod]
    public void Progress_CountsWhatIsKeptAndTheRoot()
    {
        ScanProgressFilter filter = new(new SmallFiles(), ["/a", "/b"]);

        bool keepsDirectory = filter.IncludesDirectory(Entry("/a/d", 0));
        ScanProgress first = filter.Progress;
        filter.IncludesFile(Entry("/b/small", 5));
        bool keepsLarge = filter.IncludesFile(Entry("/b/large", 500));

        Assert.IsTrue(keepsDirectory);
        Assert.AreEqual(new ScanProgress(1, 0, 1), first);
        Assert.IsFalse(keepsLarge);
        Assert.AreEqual(new ScanProgress(2, 5, 2), filter.Progress);
        Assert.IsTrue(filter.FiltersFiles);
        Assert.IsTrue(filter.HidesDirectoriesWithoutFiles);
        Assert.IsTrue(filter.MayIncludeByName(Entry("/b/any", 500)));
        Assert.AreEqual(new ScanProgress(2, 5, 2), filter.Progress);
    }

    [TestMethod]
    public void Stop_KeepsNothingMore()
    {
        ScanProgressFilter filter = new(new SmallFiles(), ["/a"]);
        bool wasStopped = filter.Stopped.IsCancellationRequested;

        filter.Stop();

        Assert.IsFalse(wasStopped);
        Assert.IsTrue(filter.Stopped.IsCancellationRequested);
        Assert.IsFalse(filter.IncludesDirectory(Entry("/a/d", 0)));
        Assert.IsFalse(filter.IncludesFile(Entry("/a/small", 5)));
        Assert.IsFalse(filter.MayIncludeByName(Entry("/a/small", 5)));
    }

    private static ScanEntry Entry(string path, long size) => new(path, path, ScanEntryKind.RegularFile, size, size, DateTimeOffset.UnixEpoch);

    private sealed class SmallFiles : IScanFilter
    {
        public bool FiltersFiles => true;

        public bool HidesDirectoriesWithoutFiles => true;

        public bool IncludesDirectory(ScanEntry directory) => true;

        public bool IncludesFile(ScanEntry file) => file.DiskUsage < 100;
    }
}
