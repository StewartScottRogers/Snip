namespace Snip.UnixPaths;

[TestClass]
public sealed class UnreadableWorkingDirectoryTests
{
    [TestMethod]
    [DataRow("/work", false)]
    [DataRow("/work/d\uFFFD", false)]
    public void IsNotUtf8_PathThatIsText_IsFalse(string path, bool expected) =>
        Assert.AreEqual(expected, UnreadableWorkingDirectory.IsNotUtf8(() => path));

    [TestMethod]
    public void IsNotUtf8_PathWithAByteOutsideUtf8_IsTrue() =>
        Assert.IsTrue(UnreadableWorkingDirectory.IsNotUtf8(() => "/work/" + PathBytes.TextOf([0x64, 0xFF])));

    [TestMethod]
    public void IsNotUtf8_DirectoryThatWasDeleted_IsFalse() =>
        Assert.IsFalse(UnreadableWorkingDirectory.IsNotUtf8(() => throw new FileNotFoundException()));

    [TestMethod]
    public void IsNotUtf8_DirectoryThatMayNotBeSearched_IsFalse() =>
        Assert.IsFalse(UnreadableWorkingDirectory.IsNotUtf8(() => throw new UnauthorizedAccessException()));
}
