namespace Snip.Gdu.Scanner.Windows;

[TestClass]
public sealed class MountPointsTests
{
    [TestMethod]
    [DataRow(@"C:\a", @"\\?\C:\a")]
    [DataRow(@"\\server\share\a", @"\\?\UNC\server\share\a")]
    [DataRow(@"\\?\C:\a", @"\\?\C:\a")]
    public void Verbatim_Path_IsTakenAsItIs(string path, string expected) => Assert.AreEqual(expected, MountPoints.Verbatim(path));

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void HasMountPointTag_NothingThere_IsFalse() =>
        Assert.IsFalse(MountPoints.HasMountPointTag(Path.Join(Path.GetTempPath(), "snip-gdu-no-such-entry")));
}
