namespace Snip.Duff;

[TestClass]
public sealed class DiskDuffFileSystemTests
{
    private readonly DiskDuffFileSystem fileSystem = new();
    private string directory = string.Empty;

    [TestInitialize]
    public void CreateTree()
    {
        directory = Directory.CreateTempSubdirectory("snip-duff-").FullName;
        Directory.CreateDirectory(Path.Join(directory, "folder"));
        File.WriteAllText(Path.Join(directory, "file"), "hello");
        File.WriteAllText(Path.Join(directory, ".hidden"), "x");
        File.CreateSymbolicLink(Path.Join(directory, "link"), Path.Join(directory, "file"));
        Directory.CreateSymbolicLink(Path.Join(directory, "folderlink"), Path.Join(directory, "folder"));
    }

    [TestCleanup]
    public void DeleteTree() => Directory.Delete(directory, recursive: true);

    [TestMethod]
    public void GetStatus_RegularFile_HasItsSizeAndIdentity()
    {
        DuffPathStatus status = fileSystem.GetStatus(Path.Join(directory, "file"), followLink: false);

        Assert.AreEqual(DuffPathKind.Regular, status.Kind);
        Assert.AreEqual(5L, status.Size);
        Assert.IsNotNull(status.Identity);
    }

    [TestMethod]
    public void GetStatus_Directory_IsADirectory()
    {
        Assert.AreEqual(DuffPathKind.Directory, fileSystem.GetStatus(Path.Join(directory, "folder"), followLink: false).Kind);
    }

    [TestMethod]
    public void GetStatus_Link_IsALinkUnlessFollowed()
    {
        string link = Path.Join(directory, "link");

        Assert.AreEqual(DuffPathKind.SymbolicLink, fileSystem.GetStatus(link, followLink: false).Kind);
        DuffPathStatus followed = fileSystem.GetStatus(link, followLink: true);
        Assert.AreEqual(DuffPathKind.Regular, followed.Kind);
        Assert.AreEqual(5L, followed.Size);
        Assert.AreEqual(fileSystem.GetStatus(Path.Join(directory, "file"), followLink: false).Identity, followed.Identity);
        Assert.AreEqual(DuffPathKind.Directory, fileSystem.GetStatus(Path.Join(directory, "folderlink"), followLink: true).Kind);
    }

    [TestMethod]
    public void GetStatus_MissingPath_ThrowsWhatReadsAsNoSuchFile()
    {
        Exception error = Assert.Throws<Exception>(() => fileSystem.GetStatus(Path.Join(directory, "gone"), followLink: false));

        Assert.AreEqual("No such file or directory", DuffErrorText.Describe(error));
    }

    [TestMethod]
    public void ListNames_ListsHiddenNamesToo()
    {
        CollectionAssert.AreEquivalent(new[] { ".hidden", "file", "folder", "folderlink", "link" }, fileSystem.ListNames(directory).ToArray());
    }

    [TestMethod]
    public void OpenRead_ReadsTheContents()
    {
        using Stream stream = fileSystem.OpenRead(Path.Join(directory, "file"));
        using StreamReader reader = new(stream);

        Assert.AreEqual("hello", reader.ReadToEnd());
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow(" ")]
    [DataRow("   ")]
    public void GetStatus_OnlySpacesOnWindows_ReadsAsNoSuchFile(string path)
    {
        FileNotFoundException error = Assert.ThrowsExactly<FileNotFoundException>(() => fileSystem.GetStatus(path, followLink: false));

        Assert.AreEqual("No such file or directory", DuffErrorText.Describe(error));
    }
}
