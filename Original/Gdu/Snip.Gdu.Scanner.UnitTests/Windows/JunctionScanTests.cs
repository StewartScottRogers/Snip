namespace Snip.Gdu.Scanner.Windows;

/// <summary>
/// How the scan sees a junction and a mounted volume, in a temporary directory: <c>scanned/junction</c> and
/// <c>scanned/volume</c> lead to <c>target</c>, which holds a file of 7 bytes. Measured with the pinned gdu.exe (ADR-0219).
/// </summary>
[TestClass]
[OSCondition(OperatingSystems.Windows)]
public sealed class JunctionScanTests
{
    private readonly string _top = Directory.CreateTempSubdirectory("snip-gdu-junction-").FullName;

    [TestInitialize]
    public void CreateTree()
    {
        Directory.CreateDirectory(PathOf("scanned"));
        Directory.CreateDirectory(PathOf("target"));
        File.WriteAllBytes(PathOf("target", "file"), new byte[7]);
        DirectoryJunction.Create(PathOf("scanned", "junction"), PathOf("target"));
        DirectoryJunction.Create(PathOf("scanned", "volume"), DirectoryJunction.OnItsVolume(PathOf("target")));
        DirectoryJunction.Create(PathOf("scanned", "broken"), PathOf("nothing"));
        Directory.CreateSymbolicLink(PathOf("scanned", "symlink"), PathOf("target"));
    }

    [TestCleanup]
    public void DeleteTree() => DirectoryJunction.DeleteTree(_top);

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void ReadDirectory_Junctions_AreRegularFilesOfNoBytes(bool windows)
    {
        Dictionary<string, ScanEntry> entries = new SystemScanFileSystem(windows).ReadDirectory(PathOf("scanned")).ToDictionary(entry => entry.Name);

        foreach (string name in new[] { "junction", "volume", "broken" })
        {
            Assert.AreEqual(ScanEntryKind.RegularFile, entries[name].Kind, name);
            Assert.AreEqual(0, entries[name].ApparentSize, name);
            Assert.AreEqual(0, entries[name].DiskUsage, name);
        }

        Assert.AreEqual(ScanEntryKind.SymbolicLink, entries["symlink"].Kind);
    }

    [TestMethod]
    public void GetEntry_Junction_IsALinkSoThatARootCanBeFollowed() =>
        Assert.AreEqual(ScanEntryKind.SymbolicLink, new SystemScanFileSystem().GetEntry(PathOf("scanned", "junction"))!.Kind);

    [TestMethod]
    [DataRow("junction")]
    [DataRow("volume")]
    public async Task ScanAsync_JunctionAsTheRoot_ListsWhatItLeadsTo(string name)
    {
        DirectoryScanner scanner = new(new SystemScanFileSystem(), IncludeEverythingScanFilter.Instance, new ScanOptions());

        ScanOutcome outcome = await scanner.ScanAsync([PathOf("scanned", name)], CancellationToken.None);

        DiskDirectory root = Assert.IsInstanceOfType<DiskDirectory>(outcome.Root);
        Assert.AreEqual(PathOf("scanned", name), root.Name);
        Assert.AreEqual("file:7", string.Join(' ', root.Children.Select(child => $"{child.Name}:{child.ApparentSize}")));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task ScanAsync_DirectoryWithJunctions_NeverGoesThroughOne(bool followSymlinks)
    {
        DirectoryScanner scanner = new(new SystemScanFileSystem(), IncludeEverythingScanFilter.Instance, new ScanOptions { FollowSymlinks = followSymlinks });

        ScanOutcome outcome = await scanner.ScanAsync([PathOf("scanned")], CancellationToken.None);

        DiskDirectory root = Assert.IsInstanceOfType<DiskDirectory>(outcome.Root);
        Assert.AreEqual(0, root.ApparentSize);
        Assert.AreSequenceEqual(["broken: ", "junction: ", "symlink:@", "volume: "], root.Children.Select(child => $"{child.Name}:{child.Flag}"));
        Assert.IsTrue(root.Children.All(child => child is DiskFile));
        Assert.AreEqual(string.Empty, root.Children.OfType<DiskFile>().Single(file => file.Name == "junction").SymlinkTarget);
    }

    private string PathOf(params string[] names) => Path.Join([_top, .. names]);
}
