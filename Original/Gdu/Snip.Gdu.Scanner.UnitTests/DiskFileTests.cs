namespace Snip.Gdu.Scanner;

/// <summary>A scanned file's symbolic link text, as gdu 6.0.0 keeps it for <c>--show-symlink-target</c> (measured on Linux: a listed link keeps its own text, followed or not; a scanned root keeps none).</summary>
[TestClass]
public sealed class DiskFileTests
{
    [TestMethod]
    public void SymlinkTarget_NotSet_IsEmpty()
    {
        DiskFile file = new("f", new ScanEntry("f", "/f", ScanEntryKind.RegularFile, 1, 1, InMemoryScanFileSystem.Epoch));

        Assert.AreEqual(string.Empty, file.SymlinkTarget);
    }

    [TestMethod]
    public async Task SymlinkTarget_LinkBelowARoot_IsTheLinksOwnText()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/r").AddFile("/r/real.txt", 100).AddLink("/r/up", "../real.txt").AddLink("/r/broken", "nothere.txt");

        DiskDirectory root = (DiskDirectory)(await ScanAsync(disk, followSymlinks: false, "/r")).Root!;

        Assert.AreEqual("../real.txt", Child(root, "up").SymlinkTarget);
        Assert.AreEqual("nothere.txt", Child(root, "broken").SymlinkTarget);
        Assert.AreEqual(string.Empty, Child(root, "real.txt").SymlinkTarget);
    }

    [TestMethod]
    public async Task SymlinkTarget_FollowedLink_KeepsTheLinksText()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/r").AddFile("/real.txt", 100).AddLink("/r/abs", "/real.txt");

        DiskDirectory root = (DiskDirectory)(await ScanAsync(disk, followSymlinks: true, "/r")).Root!;

        DiskFile followed = Child(root, "abs");
        Assert.AreEqual(100, followed.ApparentSize);
        Assert.AreEqual("/real.txt", followed.SymlinkTarget);
    }

    [TestMethod]
    public async Task SymlinkTarget_LinkScannedAsARoot_IsEmpty()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/r").AddFile("/real.txt", 9).AddLink("/r/up", "../real.txt");

        DiskItem root = (await ScanAsync(disk, followSymlinks: false, "/r/up")).Root!;

        Assert.AreEqual(string.Empty, ((DiskFile)root).SymlinkTarget);
    }

    [TestMethod]
    public async Task SymlinkTarget_SeamReadsNoText_IsEmpty()
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/r").AddFile("/r/special", 0, kind: ScanEntryKind.SymbolicLink);

        DiskDirectory root = (DiskDirectory)(await ScanAsync(disk, followSymlinks: false, "/r")).Root!;

        Assert.AreEqual(string.Empty, Child(root, "special").SymlinkTarget);
    }

    private static Task<ScanOutcome> ScanAsync(InMemoryScanFileSystem disk, bool followSymlinks, string path) =>
        new DirectoryScanner(disk, IncludeEverythingScanFilter.Instance, new ScanOptions { Sequential = true, FollowSymlinks = followSymlinks })
            .ScanAsync([path], CancellationToken.None);

    private static DiskFile Child(DiskDirectory directory, string name) => (DiskFile)directory.Children.Single(child => child.Name == name);
}
