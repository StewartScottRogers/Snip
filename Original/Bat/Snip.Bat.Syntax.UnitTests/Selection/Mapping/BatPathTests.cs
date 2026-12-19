namespace Snip.Bat.Syntax.Selection.Mapping;

[TestClass]
public sealed class BatPathTests
{
    [TestMethod]
    [DataRow("a\\b/c", true, "a/b/c")]
    [DataRow("a\\b/c", false, "a\\b/c")]
    public void Normalize_Backslashes_TurnIntoSlashesOnlyWhereTheySeparate(string path, bool backslashSeparates, string expected)
    {
        Assert.AreEqual(expected, BatPath.Normalize(path, backslashSeparates));
    }

    [TestMethod]
    [DataRow("/a/b.rs", "b.rs")]
    [DataRow("b.rs", "b.rs")]
    [DataRow("/a/b/", "b")]
    [DataRow("/a/b/.", "b")]
    [DataRow("/a/..", null)]
    [DataRow("", null)]
    [DataRow("/", null)]
    public void FileName_Path_IsItsLastComponentAsRustReadsIt(string path, string? expected)
    {
        Assert.AreEqual(expected, BatPath.FileName(path));
    }

    [TestMethod]
    [DataRow("/a/x.json~", "x.json", "/a/x.json")]
    [DataRow("x.json~", "x.json", "x.json")]
    [DataRow("/a/b/", "c", "/a/c")]
    public void WithFileName_Path_ReplacesItsLastComponent(string path, string fileName, string expected)
    {
        Assert.AreEqual(expected, BatPath.WithFileName(path, fileName));
    }

    [TestMethod]
    [DataRow("x.rs", "rs")]
    [DataRow("x.tar.gz", "gz")]
    [DataRow("x.", "")]
    [DataRow(".bashrc", "")]
    [DataRow("Makefile", "")]
    public void Extension_FileName_IsTheTextAfterItsLastDot(string fileName, string expected)
    {
        Assert.AreEqual(expected, BatPath.Extension(fileName));
    }
}
