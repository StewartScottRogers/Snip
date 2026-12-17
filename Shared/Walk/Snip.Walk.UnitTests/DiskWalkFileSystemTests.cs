namespace Snip.Walk;

[TestClass]
public sealed class DiskWalkFileSystemTests
{
    private readonly DiskWalkFileSystem _disk = new();
    private string _directory = "";

    [TestInitialize]
    public void CreateTree()
    {
        _directory = Directory.CreateTempSubdirectory("snip-walk-").FullName;
        Directory.CreateDirectory(Path.Join(_directory, "folder"));
        File.WriteAllText(Path.Join(_directory, "file"), "x");
        File.CreateSymbolicLink(Path.Join(_directory, "link"), "file");
        Directory.CreateSymbolicLink(Path.Join(_directory, "folderlink"), "folder");
    }

    [TestCleanup]
    public void DeleteTree() => Directory.Delete(_directory, recursive: true);

    [TestMethod]
    public void List_Directory_GivesEveryEntryAndMarksLinks()
    {
        DirectoryItem[] items = [.. _disk.List(_directory).OrderBy(item => item.Name, StringComparer.Ordinal)];

        Assert.AreEqual("file folder folderlink link", string.Join(' ', items.Select(item => item.Name)));
        Assert.AreEqual("folderlink link", string.Join(' ', items.Where(item => item.IsLink).Select(item => item.Name)));
        Assert.IsTrue(items[1].Attributes.HasFlag(FileAttributes.Directory));
        Assert.IsFalse(items[0].Attributes.HasFlag(FileAttributes.Directory));
    }

    [TestMethod]
    public void List_MissingDirectory_Throws() =>
        Assert.ThrowsExactly<DirectoryNotFoundException>(() => _disk.List(Path.Join(_directory, "gone")).Any());

    [TestMethod]
    public void Describe_FileAndLink_DoesNotFollowTheLink()
    {
        Assert.IsFalse(_disk.Describe(Path.Join(_directory, "file")).IsLink);
        Assert.IsTrue(_disk.Describe(Path.Join(_directory, "link")).IsLink);
        Assert.AreEqual("folder", _disk.Describe(Path.Join(_directory, "folder") + Path.DirectorySeparatorChar).Name);
    }

    [TestMethod]
    public void Follow_PathsToOneFile_GiveOneIdentity()
    {
        FollowedFile file = _disk.Follow(Path.Join(_directory, "file"));
        FollowedFile folder = _disk.Follow(Path.Join(_directory, "folder"));

        Assert.AreEqual(file, _disk.Follow(Path.Join(_directory, "link")));
        Assert.AreEqual(folder, _disk.Follow(Path.Join(_directory, "folderlink")));
        Assert.AreNotEqual(file.Identity, folder.Identity);
        Assert.AreEqual(file.Identity.FileSystem, folder.Identity.FileSystem);
        Assert.IsTrue(folder.Attributes.HasFlag(FileAttributes.Directory));
        Assert.IsFalse(file.Attributes.HasFlag(FileAttributes.Directory));
    }

    [TestMethod]
    public void Follow_MissingFile_ThrowsWithThePath()
    {
        string path = Path.Join(_directory, "gone");

        IOException thrown = Assert.ThrowsExactly<IOException>(() => _disk.Follow(path));

        Assert.Contains(path, thrown.Message);
    }
}
