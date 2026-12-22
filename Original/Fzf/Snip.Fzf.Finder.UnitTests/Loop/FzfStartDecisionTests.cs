namespace Snip.Fzf.Finder.Loop;

[TestClass]
public sealed class FzfStartDecisionTests
{
    [TestMethod]
    [DataRow("--select-1", 2, false, "Start")]
    [DataRow("--select-1", 1, false, "Wait")]
    [DataRow("--select-1", 1, true, "PrintAndEnd")]
    [DataRow("--select-1", 0, true, "Start")]
    [DataRow("--exit-0", 1, false, "Start")]
    [DataRow("--exit-0", 0, false, "Wait")]
    [DataRow("--exit-0", 0, true, "PrintAndEnd")]
    [DataRow("--sync", 5, false, "Wait")]
    [DataRow("--sync", 5, true, "Start")]
    [DataRow("--exact", 5, true, "Wait")]
    public void OnResults_ForEachOption_ChoosesAsFzf(string option, int matches, bool isComplete, string expected)
    {
        FzfStartDecision decision = new(FinderRun.OptionsOf(option), mostItems: null);

        Assert.AreEqual(expected, decision.OnResults(matches, 9, isComplete).ToString());
    }

    [TestMethod]
    [DataRow("--exact", 2, false, "Wait")]
    [DataRow("--exact", 3, false, "Start")]
    [DataRow("--exact", 2, true, "Start")]
    [DataRow("--select-1", 3, true, "Wait")]
    public void OnCandidates_ForAHeightOfThreeItems_ChoosesAsFzf(string option, int items, bool isComplete, string expected)
    {
        FzfStartDecision decision = new(FinderRun.OptionsOf(option), mostItems: 3);

        Assert.AreEqual(expected, decision.OnCandidates(items, isComplete).ToString());
        Assert.IsFalse(decision.StartsAtOnce);
    }
}
