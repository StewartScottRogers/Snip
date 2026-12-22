namespace Snip.Fzf.Source.Walking;

[TestClass]
public sealed class FzfWalkerPathsTests
{
    [TestMethod]
    [DataRow("src//", false, "src")]
    [DataRow("//", false, "/")]
    [DataRow("./", false, ".")]
    [DataRow("", false, "")]
    [DataRow("src/", true, "src/")]
    public void CleanRoot_TrailingSlashes_GoExceptOnWindows(string root, bool onWindows, string expected) =>
        Assert.AreEqual(expected, new FzfWalkerPaths(onWindows, usesForwardSlashes: false).CleanRoot(root));

    [TestMethod]
    [DataRow("./a", "a")]
    [DataRow(".\\a", "a")]
    [DataRow("././a", "a")]
    [DataRow("./", ".")]
    [DataRow(".", ".")]
    [DataRow("../a", "../a")]
    [DataRow(".a", ".a")]
    public void Shown_LeadingDotSlash_IsDropped(string path, string expected) =>
        Assert.AreEqual(expected, new FzfWalkerPaths(onWindows: false, usesForwardSlashes: false).Shown(path));

    [TestMethod]
    [DataRow(false, false, '/')]
    [DataRow(true, false, '\\')]
    [DataRow(true, true, '/')]
    public void Separator_IsABackslashOnlyOnWindowsWithoutForwardSlashes(bool onWindows, bool usesForwardSlashes, char expected) =>
        Assert.AreEqual(expected, new FzfWalkerPaths(onWindows, usesForwardSlashes).Separator);
}
