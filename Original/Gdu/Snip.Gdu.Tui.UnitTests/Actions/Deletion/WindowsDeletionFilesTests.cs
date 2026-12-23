namespace Snip.Gdu.Tui.Actions.Deletion;

/// <summary>What only Windows does, in a temporary directory.</summary>
[TestClass]
[OSCondition(OperatingSystems.Windows)]
public sealed class WindowsDeletionFilesTests
{
    private const string InUse = "The process cannot access the file because it is being used by another process.";

    private readonly TemporaryDeletionTree tree = new();
    private readonly WindowsDeletionFiles files = new();

    [TestCleanup]
    public void DeleteTree() => tree.Dispose();

    [TestMethod]
    public void DeleteEntry_ReadOnlyFile_IsDeletedThoughItCannotBeTruncated()
    {
        string path = tree.PathOf("in", "file");
        File.SetAttributes(path, FileAttributes.ReadOnly);

        Assert.IsNull(files.LookAt(path));
        Assert.AreEqual("Access is denied.", files.Truncate(path));
        Assert.IsNull(files.DeleteEntry(path, isDirectory: false));
        Assert.IsFalse(File.Exists(path));
    }

    [TestMethod]
    public void DeleteEntry_FileInUse_SaysSo()
    {
        string path = tree.PathOf("in", "file");
        using FileStream held = new(path, FileMode.Open, FileAccess.Read, FileShare.None);

        Assert.AreEqual(InUse, files.DeleteEntry(path, isDirectory: false));
        Assert.AreEqual(InUse, files.LookAt(path));
        Assert.AreEqual(DiskEntryKind.File, files.KindOf(path));
    }

    [TestMethod]
    public void DeleteEntry_NameThatEndsWithADot_IsNotTakenForTheNameWithoutIt()
    {
        File.WriteAllText(@"\\?\" + tree.PathOf("in", "file."), "dotted");

        Assert.IsNull(files.DeleteEntry(tree.PathOf("in", "file."), isDirectory: false));

        Assert.IsTrue(File.Exists(tree.PathOf("in", "file")));
        Assert.DoesNotContain("file.", files.ListNames(tree.PathOf("in"), out _));
    }

    [TestMethod]
    public void KindOf_NameWindowsRefuses_IsAFileThatCannotBeDeleted()
    {
        string path = tree.PathOf("in", "a<b");

        Assert.AreEqual(DiskEntryKind.File, files.KindOf(path));
        Assert.AreEqual("The filename, directory name, or volume label syntax is incorrect.", files.DeleteEntry(path, isDirectory: false));
    }

    [TestMethod]
    [DataRow(FileAttributes.Directory | FileAttributes.ReparsePoint, 0xA0000003u, "Link", DisplayName = "junction or mounted volume")]
    [DataRow(FileAttributes.Archive | FileAttributes.ReparsePoint, 0xA000000Cu, "Link", DisplayName = "symbolic link")]
    [DataRow(FileAttributes.Directory | FileAttributes.ReparsePoint, 0x9000001Au, "Directory", DisplayName = "cloud directory")]
    [DataRow(FileAttributes.Directory, 0xA0000003u, "Directory", DisplayName = "directory")]
    [DataRow(FileAttributes.Archive, 0u, "File", DisplayName = "file")]
    public void KindOf_AttributesAndTag_TellLinksFromCloudFiles(FileAttributes attributes, uint tag, string expected) =>
        Assert.AreEqual(expected, WindowsDeletionFiles.KindOf(attributes, tag).ToString());

    [TestMethod]
    [DataRow(@"C:\a", @"\\?\C:\a")]
    [DataRow(@"\\server\share\a", @"\\?\UNC\server\share\a")]
    [DataRow(@"\\?\C:\a", @"\\?\C:\a")]
    public void Verbatim_Path_IsTakenAsItIs(string path, string expected) => Assert.AreEqual(expected, WindowsDeletionFiles.Verbatim(path));
}
