namespace Snip.Bat.Themes.Engine;

[TestClass]
public sealed class ScopeTests
{
    [TestMethod]
    [DataRow("keyword", "keyword.control.rust", true)]
    [DataRow("keyword.control", "keyword.control", true)]
    [DataRow("keyword", "keywords.control", false)]
    [DataRow("keyword.control.rust", "keyword.control", false)]
    [DataRow("keyword.other", "keyword.control", false)]
    public void IsPrefixOf_Atoms_MatchesWholeAtoms(string selector, string scope, bool expected)
    {
        bool prefix = Scope.Parse(selector).IsPrefixOf(Scope.Parse(scope));

        Assert.AreEqual(expected, prefix);
    }

    [TestMethod]
    public void Parse_TrailingDots_AreDropped()
    {
        Scope scope = Scope.Parse("keyword.control..");

        Assert.AreEqual(2, scope.AtomCount);
        Assert.AreEqual("keyword.control", scope.ToString());
    }
}
