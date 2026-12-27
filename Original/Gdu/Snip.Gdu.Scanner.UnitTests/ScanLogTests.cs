using System.Collections.Concurrent;
using Snip.Gdu.Scanner.Filters;

namespace Snip.Gdu.Scanner;

[TestClass]
public sealed class ScanLogTests
{
    private sealed class RecordedLog : IScanLog
    {
        public ConcurrentBag<string> Lines { get; } = [];

        public void DirectoryIgnored(string fullPath) => Lines.Add("directory " + fullPath);

        public void DirectoryOnAnotherDeviceIgnored(string fullPath) => Lines.Add("device " + fullPath);

        public void FileIgnoredByName(string name) => Lines.Add("file " + name);

        public void ReadFailed(string fullPath, string error) => Lines.Add($"unread {fullPath}: {error}");
    }

    // The errors are gdu 6.0.0's own, measured on Windows.
    [TestMethod]
    [DataRow(true, "GetFileAttributesEx nowhere: The system cannot find the file specified.")]
    [DataRow(false, "stat nowhere: no such file or directory")]
    public async Task ScanAsync_Log_IsToldOfWhatIsLeftOutAndUnread(bool windows, string brokenLinkError)
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem(windows)
            .AddDirectory("/work")
            .AddDirectory("/work/t")
            .AddDirectory("/work/t/.h")
            .AddDirectory("/work/t/mounted")
            .AddDirectory("/work/t/denied")
            .AddFile("/work/t/a.txt", 1)
            .AddFile("/work/t/b.yaml", 1)
            .AddLink("/work/t/link.txt", "nowhere")
            .AddFile("/work/t/refused.txt", 1)
            .RefuseStatus("/work/t/refused.txt", "permission denied")
            .MakeUnreadable("/work/t/denied", "Access is denied.");
        disk.MountPoints.AddRange(["/", "/work/t/mounted"]);
        RecordedLog log = new();
        AllOfScanFilter filter = new([HiddenDirectoryFilter.Instance, new FileTypeFilter(["txt"], [])]);

        await new DirectoryScanner(disk, filter, new ScanOptions { NoCross = true, FollowSymlinks = true, Log = log }).ScanAsync(["t"], CancellationToken.None);

        CollectionAssert.AreEquivalent(
            new[]
            {
                "directory /work/t/.h",
                "directory /work/t/mounted",
                "file b.yaml",
                "unread /work/t/denied: open /work/t/denied: Access is denied.",
                "unread /work/t/link.txt: " + brokenLinkError,
                "unread /work/t/refused.txt: lstat /work/t/refused.txt: permission denied",
            },
            log.Lines);
    }

    [TestMethod]
    public void MountPointsBelow_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => ScanRoots.MountPointsBelow(null!, new InMemoryScanFileSystem()));
        Assert.ThrowsExactly<ArgumentNullException>(() => ScanRoots.MountPointsBelow([], null!));
    }
}
