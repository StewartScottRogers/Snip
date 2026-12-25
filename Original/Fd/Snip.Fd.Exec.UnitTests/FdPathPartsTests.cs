namespace Snip.Fd.Exec;

[TestClass]
public sealed class FdPathPartsTests
{
    private static readonly FdPathParts Unix = new(FdPathSyntax.Unix);
    private static readonly FdPathParts Windows = new(FdPathSyntax.Windows);

    [TestMethod]
    [DataRow("./docs/readme.md", "readme.md")]
    [DataRow("a/b/", "b")]
    [DataRow("noext", "noext")]
    [DataRow("", "")]
    [DataRow("/", "/")]
    [DataRow("a/.", "a/.")]
    [DataRow("a/..", "a/..")]
    [DataRow("C:", "C:")]
    public void Basename_UnixPath_ReturnsLastComponentOrWholePath(string path, string expected)
    {
        string basename = Unix.Basename(path);

        Assert.AreEqual(expected, basename);
    }

    [TestMethod]
    [DataRow("./docs\\readme.md", "readme.md")]
    [DataRow("C:", "C:")]
    [DataRow("ab", "ab")]
    [DataRow("1:", "1:")]
    [DataRow("C:x", "x")]
    [DataRow("C:s\\x", "x")]
    [DataRow("C:..", "C:..")]
    [DataRow("C:\\", "C:\\")]
    public void Basename_WindowsPath_ReturnsLastComponentOrWholePathForADrive(string path, string expected)
    {
        string basename = Windows.Basename(path);

        Assert.AreEqual(expected, basename);
    }

    [TestMethod]
    [DataRow("./docs/readme.md", "./docs")]
    [DataRow("./a.tar.gz", ".")]
    [DataRow("a.txt", ".")]
    [DataRow("a//b", "a")]
    [DataRow("/a", "/")]
    [DataRow("/", "/")]
    [DataRow("", "")]
    public void Parent_UnixPath_ReturnsParentAsWritten(string path, string expected)
    {
        string parent = Unix.Parent(path);

        Assert.AreEqual(expected, parent);
    }

    [TestMethod]
    [DataRow("./docs\\sub\\.hidden", "./docs\\sub")]
    [DataRow("C:\\a", "C:\\")]
    [DataRow("C:", "C:")]
    [DataRow("C:\\", "C:\\")]
    [DataRow("C:x", "C:")]
    [DataRow("C:s\\x", "C:s")]
    [DataRow("x", ".")]
    [DataRow("\\\\localhost\\z$\\Repos", "\\\\localhost\\z$\\")]
    public void Parent_WindowsPath_KeepsTheRootOfADriveOrAShare(string path, string expected)
    {
        string parent = Windows.Parent(path);

        Assert.AreEqual(expected, parent);
    }

    [TestMethod]
    [DataRow("a.tar.gz", "a.tar")]
    [DataRow(".hidden", ".hidden")]
    [DataRow("dot.", "dot")]
    [DataRow("noext", "noext")]
    [DataRow("..", "..")]
    public void Stem_Name_DropsTheLastExtension(string name, string expected)
    {
        string stem = FdPathParts.Stem(name);

        Assert.AreEqual(expected, stem);
    }

    [TestMethod]
    [DataRow("./a.tar.gz", "a.tar")]
    [DataRow("noext", "noext")]
    [DataRow("/a.txt", "/a")]
    [DataRow(".//x.y", "x")]
    [DataRow("../a.b", "../a")]
    [DataRow("docs/readme.md", "docs/readme")]
    [DataRow("./docs/../docs/readme.md", "docs/../docs/readme")]
    public void WithoutExtension_UnixPath_JoinsParentAndStemWithoutLeadingDot(string path, string expected)
    {
        string withoutExtension = Unix.WithoutExtension(path);

        Assert.AreEqual(expected, withoutExtension);
    }

    [TestMethod]
    [DataRow("./docs\\readme.md", "docs\\readme")]
    [DataRow("./docs/../docs/readme.md", "docs/../docs\\readme")]
    [DataRow("C:a.txt", "C:a")]
    [DataRow("C:s\\a.txt", "C:s\\a")]
    [DataRow("./a.tar.gz", "a.tar")]
    public void WithoutExtension_WindowsPath_JoinsWithBackslash(string path, string expected)
    {
        string withoutExtension = Windows.WithoutExtension(path);

        Assert.AreEqual(expected, withoutExtension);
    }
}
