using System.Runtime.Versioning;

namespace Snip.Gdu.Tui.Actions.Deletion;

/// <summary>What only Linux and macOS do, in a temporary directory.</summary>
[TestClass]
[UnsupportedOSPlatform("windows")]
[OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
public sealed class UnixDeletionFilesTests
{
    private readonly TemporaryDeletionTree tree = new();
    private readonly UnixDeletionFiles files = new();

    [TestCleanup]
    public void DeleteTree() => tree.Dispose();

    [TestMethod]
    public void DeleteEntry_ReadOnlyFile_IsDeletedThoughItCannotBeTruncated()
    {
        if (Environment.IsPrivilegedProcess)
        {
            Assert.Inconclusive("Permissions do not bind root.");
        }

        string path = tree.PathOf("in", "file");
        File.SetUnixFileMode(path, UnixFileMode.UserRead);

        Assert.AreEqual("permission denied", files.Truncate(path));
        Assert.IsNull(files.DeleteEntry(path, isDirectory: false));
        Assert.AreEqual(DiskEntryKind.Missing, files.KindOf(path));
    }

    [TestMethod]
    public void DeleteEntry_BrokenLink_IsDeleted()
    {
        string link = tree.PathOf("in", "broken");
        File.CreateSymbolicLink(link, "nothing");

        Assert.AreEqual(DiskEntryKind.Link, files.KindOf(link));
        Assert.IsNull(files.DeleteEntry(link, isDirectory: false));
        Assert.AreEqual(DiskEntryKind.Missing, files.KindOf(link));
    }
}
