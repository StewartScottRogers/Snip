namespace Snip.Diff;

// What the real disk says of symbolic links, in a temporary directory.
[TestClass]
public sealed class DiffLinksOnDiskTests
{
    private string root = string.Empty;

    [TestInitialize]
    public void CreateRoot() => root = Directory.CreateTempSubdirectory("snip-diff-links-").FullName;

    [TestCleanup]
    public void DeleteRoot() => Directory.Delete(root, recursive: true);

    [TestMethod]
    public void OnlyALinkHasATarget_AlsoOneThatLeadsNowhere()
    {
        string file = Path.Combine(root, "f");
        string link = Path.Combine(root, "l");
        File.WriteAllText(file, "a\n");
        File.CreateSymbolicLink(link, "nowhere");
        DiskDiffFileSystem disk = new();

        Assert.AreEqual("nowhere", disk.LinkTarget(link));
        Assert.IsNull(disk.LinkTarget(file));
        Assert.IsNull(disk.LinkTarget(Path.Combine(root, "missing")));
        Assert.IsNull(disk.LinkTarget(string.Empty));
    }

    [TestMethod]
    public void ALinkNamedWithASeparatorAfterIt_IsWhatItLeadsTo()
    {
        string link = Path.Combine(root, "ld");
        _ = Directory.CreateDirectory(Path.Combine(root, "d"));
        Directory.CreateSymbolicLink(link, "d");
        DiskDiffFileSystem disk = new();

        Assert.AreEqual("d", disk.LinkTarget(link));
        Assert.IsNull(disk.LinkTarget(link + "/"));
    }
}
