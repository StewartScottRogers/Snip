namespace Snip.Bat.Syntax.Selection.Mapping;

[TestClass]
public sealed class IgnoredSuffixesTests
{
    [TestMethod]
    public void Suffixes_ByDefault_AreBatsFifteenInOrder()
    {
        IgnoredSuffixes suffixes = new();

        Assert.HasCount(15, suffixes.Suffixes);
        Assert.AreEqual("~", suffixes.Suffixes[0]);
        Assert.AreEqual(".in", suffixes.Suffixes[^1]);
    }

    [TestMethod]
    [DataRow("x.json~", "x.json")]
    [DataRow("x.json.bak", "x.json")]
    [DataRow("x.yml.dpkg-dist", "x.yml")]
    [DataRow("Makefile.in", "Makefile")]
    [DataRow("~", "")]
    public void TryStrip_BatSuffix_StripsIt(string fileName, string expected)
    {
        Assert.IsTrue(new IgnoredSuffixes().TryStrip(fileName, out string stripped));
        Assert.AreEqual(expected, stripped);
    }

    [TestMethod]
    public void TryStrip_NoSuffix_ReturnsFalse()
    {
        Assert.IsFalse(new IgnoredSuffixes().TryStrip("x.json", out string stripped));
        Assert.AreEqual("", stripped);
    }

    [TestMethod]
    public void Add_Suffix_IsTriedAfterBats()
    {
        IgnoredSuffixes suffixes = new();
        suffixes.Add(".dev");
        suffixes.Add("");

        Assert.HasCount(16, suffixes.Suffixes);
        Assert.IsTrue(suffixes.TryStrip("x.json.dev", out string stripped));
        Assert.AreEqual("x.json", stripped);
    }

    [TestMethod]
    public void NullArguments_Throw()
    {
        IgnoredSuffixes suffixes = new();

        Assert.ThrowsExactly<ArgumentNullException>(() => suffixes.Add(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => suffixes.TryStrip(null!, out _));
    }
}
