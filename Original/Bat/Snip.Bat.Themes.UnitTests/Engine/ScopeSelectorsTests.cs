namespace Snip.Bat.Themes.Engine;

[TestClass]
public sealed class ScopeSelectorsTests
{
    [TestMethod]
    public void Match_SeveralSelectors_TakesTheBestScore()
    {
        ScopeSelectors selectors = ScopeSelectors.Parse("comment, source | constant.numeric");

        double? score = selectors.Match(TestThemes.Stack("source.sel constant.numeric.sel"));

        Assert.HasCount(3, selectors.Selectors);
        Assert.AreEqual(16.0, score);
    }

    [TestMethod]
    public void Match_NoSelectorMatches_IsNull()
    {
        ScopeSelectors selectors = ScopeSelectors.Parse("comment, string");

        double? score = selectors.Match(TestThemes.Stack("source.sel keyword.sel"));

        Assert.IsNull(score);
    }
}
