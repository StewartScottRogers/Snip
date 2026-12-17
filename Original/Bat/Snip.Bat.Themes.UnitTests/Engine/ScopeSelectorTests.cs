namespace Snip.Bat.Themes.Engine;

[TestClass]
public sealed class ScopeSelectorTests
{
    [TestMethod]
    public void Match_ExclusionMatches_DoesNotMatch()
    {
        ScopeSelector selector = ScopeSelector.Parse("string - meta");

        double? score = selector.Match(TestThemes.Stack("source.sel meta.block.sel string.quoted.sel"));

        Assert.IsNull(score);
    }

    [TestMethod]
    public void Match_ExclusionDoesNotMatch_ScoresThePath()
    {
        ScopeSelector selector = ScopeSelector.Parse("string - meta - comment");

        double? score = selector.Match(TestThemes.Stack("source.sel string.quoted.sel"));

        Assert.AreEqual(8.0, score);
        Assert.HasCount(2, selector.Excludes);
        Assert.IsNull(selector.SingleScope);
    }

    [TestMethod]
    public void Match_EmptyExclusion_ExcludesEveryStack()
    {
        ScopeSelector selector = ScopeSelector.Parse("string -");

        double? score = selector.Match(TestThemes.Stack("source.sel string.quoted.sel"));

        Assert.IsNull(score);
    }

    [TestMethod]
    public void Match_EmptyPath_MatchesWithScoreOne()
    {
        ScopeSelector selector = ScopeSelector.Parse(" ");

        double? score = selector.Match(TestThemes.Stack("source.sel"));

        Assert.AreEqual(1.0, score);
        Assert.IsNull(selector.SingleScope);
    }

    [TestMethod]
    public void SingleScope_OneScopeNoExclusion_IsThatScope()
    {
        ScopeSelector selector = ScopeSelector.Parse(" keyword.control ");

        Assert.AreEqual("keyword.control", selector.SingleScope?.ToString());
    }

    [TestMethod]
    public void SingleScope_TwoScopes_IsNull()
    {
        ScopeSelector selector = ScopeSelector.Parse("meta keyword");

        Assert.IsNull(selector.SingleScope);
    }
}
