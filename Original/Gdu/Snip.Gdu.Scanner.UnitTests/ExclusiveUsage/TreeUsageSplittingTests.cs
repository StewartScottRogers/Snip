using System.Collections.Concurrent;
using System.IO.Compression;

namespace Snip.Gdu.Scanner.ExclusiveUsage;

[TestClass]
public sealed class TreeUsageSplittingTests
{
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task ScanAsync_WithAMeter_CountsOnlyEachFilesOwnBytes(bool sequential)
    {
        FakeMeter meter = new("/r/kept");
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/r").AddFile("/r/f", 100).AddFile("/r/kept", 50).AddFile("/r/empty", 0)
            .AddDirectory("/r/sub").AddFile("/r/sub/g", 1000).AddLink("/r/link", "f");

        DiskDirectory root = await ScanAsync(disk, new ScanOptions { SharedUsageMeter = meter, Sequential = sequential });

        Assert.AreEqual("/r/f:200 /r/kept:100 /r/sub/g:2000", meter.Asked);
        Assert.AreEqual("empty:0 f:199 kept:100 link:2 sub:1999", string.Join(' ', root.Children.Select(child => $"{child.Name}:{child.DiskUsage}")));
        Assert.AreEqual(199 + 100 + 2 + 1999, root.DiskUsage);
        Assert.AreEqual(100 + 50 + 1 + 1000, root.ApparentSize);
        Assert.AreEqual(1, ((DiskFile)root.Children.Single(child => child.Name == "f")).SharedUsage);
        Assert.AreEqual(0, ((DiskFile)root.Children.Single(child => child.Name == "kept")).SharedUsage);
    }

    [TestMethod]
    public async Task ScanAsync_FollowedLink_MeasuresTheFileItLeadsTo()
    {
        FakeMeter meter = new();
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/r").AddFile("/f", 100).AddLink("/r/link", "/f");

        DiskDirectory root = await ScanAsync(disk, new ScanOptions { SharedUsageMeter = meter, FollowSymlinks = true });

        Assert.AreEqual("/f:200", meter.Asked);
        Assert.AreEqual(199, root.DiskUsage);
    }

    [TestMethod]
    public async Task ScanAsync_BrowsedArchive_IsNotMeasured()
    {
        FakeMeter meter = new();
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/r").AddFile("/r/a.zip", Zip()).AddFile("/r/not.zip", [1, 2, 3]);

        DiskDirectory root = await ScanAsync(disk, new ScanOptions { SharedUsageMeter = meter, BrowseArchives = true, OpenArchive = disk.OpenFile });

        Assert.AreEqual("/r/not.zip:6", meter.Asked);
        Assert.IsInstanceOfType<DiskDirectory>(root.Children.Single(child => child.Name == "a.zip"));
    }

    private static byte[] Zip()
    {
        using MemoryStream bytes = new();
        using (ZipArchive zip = new(bytes, ZipArchiveMode.Create, leaveOpen: true))
        {
            using Stream content = zip.CreateEntry("inside").Open();
            content.Write([1, 2, 3, 4]);
        }

        return bytes.ToArray();
    }

    private static async Task<DiskDirectory> ScanAsync(InMemoryScanFileSystem disk, ScanOptions options) =>
        (DiskDirectory)(await new DirectoryScanner(disk, IncludeEverythingScanFilter.Instance, options).ScanAsync(["/r"], CancellationToken.None)).Root!;

    // Every file shares one byte, but those it cannot measure.
    private sealed class FakeMeter(params string[] unmeasured) : ISharedUsageMeter
    {
        private readonly ConcurrentBag<string> _asked = [];

        public string Asked => string.Join(' ', _asked.Order(StringComparer.Ordinal));

        public UsageSplit? Measure(string path, long diskUsage)
        {
            _asked.Add($"{path}:{diskUsage}");
            return unmeasured.Contains(path) ? null : new UsageSplit(diskUsage - 1, 1);
        }
    }
}
