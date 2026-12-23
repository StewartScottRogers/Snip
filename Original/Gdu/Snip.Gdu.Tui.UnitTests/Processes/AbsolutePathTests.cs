namespace Snip.Gdu.Tui.Processes;

[TestClass]
public sealed class AbsolutePathTests
{
    [TestMethod]
    [DataRow("/", false, true)]
    [DataRow("/a", false, true)]
    [DataRow("a/b", false, false)]
    [DataRow("", false, false)]
    [DataRow(@"C:\", false, false)]
    [DataRow(@"C:\a", true, true)]
    [DataRow("C:/a", true, true)]
    [DataRow(@"\\server\share", true, true)]
    [DataRow("//server/share", true, true)]
    [DataRow("C:a", true, false)]
    [DataRow("C:", true, false)]
    [DataRow(@"\a", true, false)]
    [DataRow("/a", true, false)]
    [DataRow(@"a\b", true, false)]
    [DataRow("", true, false)]
    public void Is_EachSystem_NeedsARoot(string path, bool isWindows, bool expected) => Assert.AreEqual(expected, AbsolutePath.Is(path, isWindows));
}
