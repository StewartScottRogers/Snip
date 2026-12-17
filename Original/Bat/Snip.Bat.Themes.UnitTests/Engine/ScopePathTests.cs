namespace Snip.Bat.Themes.Engine;

[TestClass]
public sealed class ScopePathTests
{
    [TestMethod]
    public void Match_ScopesInOrder_ScoresEachAtomCountThreeBitsPerLevel()
    {
        ScopePath path = ScopePath.Parse("meta.block  keyword.other");

        double? score = path.Match(TestThemes.Stack("source.sel meta.block.sel keyword.other.sel"));

        Assert.AreEqual((2 * 8) + (2 * 64), score);
    }

    [TestMethod]
    public void Match_ScopesOutOfOrder_DoesNotMatch()
    {
        ScopePath path = ScopePath.Parse("keyword meta");

        double? score = path.Match(TestThemes.Stack("source.sel meta.block.sel keyword.other.sel"));

        Assert.IsNull(score);
    }

    [TestMethod]
    public void Match_EmptyPath_DoesNotMatch()
    {
        ScopePath path = ScopePath.Parse("  ");

        double? score = path.Match(TestThemes.Stack("source.sel"));

        Assert.IsEmpty(path.Scopes);
        Assert.IsNull(score);
    }

    [TestMethod]
    public void PowerAt_Depth_ShiftsAtomCountThreeBitsPerLevel()
    {
        double power = ScopePath.PowerAt(Scope.Parse("a.b.c"), 2);

        Assert.AreEqual(3 * 64, power);
    }
}
