namespace Snip.GoRegex;

[TestClass]
public sealed class GoRegexScriptsTests
{
    // Each measured with mlr 6.24.0 (Go 1.26.10) and gdu 6.0.0 (Go 1.27.4).
    [TestMethod]
    [DataRow("Greek", true)]
    [DataRow("Olditalic", false)]
    [DataRow("Signwriting", false)]
    [DataRow("Garay", false)]
    public void TryFind_ScriptGo127Knows_IsFoundByGo126OnlyWhenOldAndOneWord(string canonical, bool inGo126)
    {
        Assert.IsTrue(GoRegexScripts.TryFind(canonical, GoRegexVersion.Go127, out GoRegexRuneSet set));
        Assert.IsNotEmpty(set.Ranges);
        Assert.AreEqual(inGo126, GoRegexScripts.TryFind(canonical, GoRegexVersion.Go126, out _));
    }

    [TestMethod]
    [DataRow(GoRegexVersion.Go126)]
    [DataRow(GoRegexVersion.Go127)]
    public void TryFind_NoScript_IsNotFound(GoRegexVersion version)
    {
        Assert.IsFalse(GoRegexScripts.TryFind("Foo", version, out GoRegexRuneSet set));
        Assert.IsEmpty(set.Ranges);
    }
}
