namespace Snip.Ripgrep;

[TestClass]
public sealed class ParentResolvedPathTests
{
    [TestMethod]
    [DataRow("/w/a/b")]
    [DataRow("/w/a..b/...")]
    public void Of_PathWithoutAParentComponent_IsThePathItself(string path) =>
        Assert.AreEqual(path, ParentResolvedPath.Of(path, isWindows: false, _ => throw new AssertFailedException("Nothing to resolve.")));

    [TestMethod]
    public void Of_WindowsPath_IsThePathItself() =>
        Assert.AreEqual("/w/l/..", ParentResolvedPath.Of("/w/l/..", isWindows: true, _ => throw new AssertFailedException("Nothing to resolve.")));

    [TestMethod]
    [DataRow("/w/l/..", "/w/l/..", "/real")]
    [DataRow("/w/l/../", "/w/l/..", "/real/")]
    [DataRow("/w/l/../x/y", "/w/l/..", "/real/x/y")]
    [DataRow("/w/l/../m/../y", "/w/l/../m/..", "/real/y")]
    public void Of_PathWithAParentComponent_ResolvesUpToTheLastOneAndKeepsTheRest(string path, string resolved, string expected)
    {
        List<string> asked = [];

        string? reached = ParentResolvedPath.Of(path, isWindows: false, prefix =>
        {
            asked.Add(prefix);
            return "/real";
        });

        Assert.AreEqual(expected, reached);
        CollectionAssert.AreEqual(new[] { resolved }, asked);
    }

    [TestMethod]
    public void Of_PathTheSystemReachesNothingBy_IsNull() =>
        Assert.IsNull(ParentResolvedPath.Of("/w/missing/../x", isWindows: false, _ => null));
}
