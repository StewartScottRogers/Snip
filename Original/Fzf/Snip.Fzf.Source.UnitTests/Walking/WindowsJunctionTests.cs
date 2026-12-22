namespace Snip.Fzf.Source.Walking;

[TestClass]
public sealed class WindowsJunctionTests
{
    private const uint MountPoint = 0xA0000003;
    private const uint SymbolicLink = 0xA000000C;

    [TestMethod]
    [DataRow(FileAttributes.ReparsePoint | FileAttributes.Directory, MountPoint, true)]
    [DataRow(FileAttributes.ReparsePoint | FileAttributes.Directory, SymbolicLink, false)]
    [DataRow(FileAttributes.Directory, MountPoint, false)]
    public void IsJunction_NeedsAReparsePointWithTheMountPointTag(FileAttributes attributes, uint tag, bool expected) =>
        Assert.AreEqual(expected, WindowsJunction.IsJunction(attributes, tag));

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void IsAt_DirectoryOrNothing_IsFalse()
    {
        string directory = Directory.CreateTempSubdirectory("snip-fzf-junction-").FullName;
        try
        {
            Assert.IsFalse(WindowsJunction.IsAt(directory));
            Assert.IsFalse(WindowsJunction.IsAt(Path.Join(directory, "gone")));
        }
        finally
        {
            Directory.Delete(directory);
        }
    }

    [TestMethod]
    [DataRow(@"C:\a", @"\\?\C:\a")]
    [DataRow(@"\\server\share\a", @"\\?\UNC\server\share\a")]
    [DataRow(@"\\?\C:\a", @"\\?\C:\a")]
    public void WithoutLengthLimit_AnyFullPath_GetsThePrefix(string path, string expected) =>
        Assert.AreEqual(expected, WindowsJunction.WithoutLengthLimit(path));
}
