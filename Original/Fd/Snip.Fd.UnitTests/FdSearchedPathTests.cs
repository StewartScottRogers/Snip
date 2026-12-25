namespace Snip.Fd;

/// <summary>What fd 10.5.2 matches with <c>-p</c>, measured on Windows; the Unix rows follow Rust's <c>Path::join</c>.</summary>
[TestClass]
public sealed class FdSearchedPathTests
{
    [TestMethod]
    [DataRow("./sub\\b.rs", "Z:\\w\\sub\\b.rs")]
    [DataRow("././/sub/x\\b.rs", "Z:\\w\\sub/x\\b.rs")]
    [DataRow("./sub/./x", "Z:\\w\\sub/./x")]
    [DataRow("..\\w\\b.rs", "Z:\\w\\..\\w\\b.rs")]
    [DataRow("./", "Z:\\w\\")]
    [DataRow(".git", "Z:\\w\\.git")]
    [DataRow(".", "Z:\\w\\.")]
    [DataRow("Z:sub\\b.rs", "Z:sub\\b.rs")]
    [DataRow("Z:/w\\b.rs", "Z:/w\\b.rs")]
    [DataRow("\\w\\b.rs", "Z:\\w\\b.rs")]
    [DataRow("\\\\?\\Z:\\w\\b.rs", "\\\\?\\Z:\\w\\b.rs")]
    public void Of_OnWindows_JoinsAsRustDoes(string path, string expected) => Assert.AreEqual(expected, FdSearchedPath.Of(path, "Z:\\w", '\\'));

    [TestMethod]
    [DataRow("./sub/b.rs", "/w/sub/b.rs")]
    [DataRow("sub\\b", "/w/sub\\b")]
    [DataRow("/x/b.rs", "/x/b.rs")]
    [DataRow("Z:sub", "/w/Z:sub")]
    public void Of_Elsewhere_JoinsAsRustDoes(string path, string expected) => Assert.AreEqual(expected, FdSearchedPath.Of(path, "/w", '/'));

    [TestMethod]
    public void Of_BelowTheRoot_AddsNoSecondSeparator()
    {
        Assert.AreEqual("/sub", FdSearchedPath.Of("./sub", "/", '/'));
        Assert.AreEqual("Z:\\sub", FdSearchedPath.Of("./sub", "Z:\\", '\\'));
    }
}
