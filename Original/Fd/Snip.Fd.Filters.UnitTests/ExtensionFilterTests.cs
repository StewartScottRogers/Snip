namespace Snip.Fd.Filters.UnitTests;

[TestClass]
public sealed class ExtensionFilterTests
{
    [TestMethod]
    [DataRow("rs", "main.rs", true)]
    [DataRow("RS", "Main.rs", true)]
    [DataRow(".rs", "main.RS", true)]
    [DataRow("gz", "a.tar.gz", true)]
    [DataRow("tar.gz", "a.tar.gz", true)]
    [DataRow("rs", ".rs", false)]
    [DataRow("rs", "rs", false)]
    [DataRow("rs", "main.rsx", false)]
    [DataRow("rs", "dir.rs", true)]
    [DataRow("s", "b.\u017F", true)]
    [DataRow("\u03A3", "c.\u03C2", true)]
    [DataRow("\U00010400", "w.\U00010428", true)]
    public void IsMatch_OneExtension_MatchesNameEndingInDotExtension(string extension, string name, bool expected)
    {
        Assert.AreEqual(expected, new ExtensionFilter([extension]).IsMatch(name));
    }

    [TestMethod]
    public void IsMatch_SeveralExtensions_MatchesAny()
    {
        ExtensionFilter filter = new(["rs", "bin"]);

        Assert.IsTrue(filter.IsMatch("k.bin"));
        Assert.IsTrue(filter.IsMatch("main.rs"));
        Assert.IsFalse(filter.IsMatch("data.json"));
    }
}
