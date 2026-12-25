namespace Snip.Fd.Exec;

[TestClass]
public sealed class FdPlaceholderExpanderTests
{
    [TestMethod]
    [DataRow(FdPlaceholder.Path, "./docs\\readme.md")]
    [DataRow(FdPlaceholder.Basename, "readme.md")]
    [DataRow(FdPlaceholder.Parent, "./docs")]
    [DataRow(FdPlaceholder.PathWithoutExtension, "docs\\readme")]
    [DataRow(FdPlaceholder.BasenameWithoutExtension, "readme")]
    public void Expand_WindowsPath_GivesFdsPart(FdPlaceholder placeholder, string expected)
    {
        FdPlaceholderExpander expander = new(FdPathSyntax.Windows, null);

        string part = expander.Expand(placeholder, "./docs\\readme.md");

        Assert.AreEqual(expected, part);
    }

    [TestMethod]
    [DataRow(FdPlaceholder.Path, ".#docs#readme.md")]
    [DataRow(FdPlaceholder.Parent, ".#docs")]
    [DataRow(FdPlaceholder.PathWithoutExtension, "docs#readme")]
    [DataRow(FdPlaceholder.Basename, "readme.md")]
    public void Expand_PathSeparatorSet_ReplacesEverySeparator(FdPlaceholder placeholder, string expected)
    {
        FdPlaceholderExpander expander = new(FdPathSyntax.Windows, "#");

        string part = expander.Expand(placeholder, "./docs/readme.md");

        Assert.AreEqual(expected, part);
    }

    [TestMethod]
    public void Expand_PathSeparatorSet_JoinsTheComponentsAgain()
    {
        FdPlaceholderExpander expander = new(FdPathSyntax.Windows, "#");

        Assert.AreEqual("sub#deep#..#b.rs", expander.Expand(FdPlaceholder.Path, "sub/./deep//..\\b.rs"));
        Assert.AreEqual("##server#share#x", expander.Expand(FdPlaceholder.Path, "\\\\server\\share\\x"));
    }

    [TestMethod]
    public void Constructor_NullSyntax_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new FdPlaceholderExpander(null!, null));
    }

    [TestMethod]
    public void Expand_NullPath_Throws()
    {
        FdPlaceholderExpander expander = new(FdPathSyntax.Unix, null);

        Assert.ThrowsExactly<ArgumentNullException>(() => expander.Expand(FdPlaceholder.Path, null!));
    }
}
