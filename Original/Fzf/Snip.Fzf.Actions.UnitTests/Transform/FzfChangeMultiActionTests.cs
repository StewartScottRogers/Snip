namespace Snip.Fzf.Actions.Transform;

/// <summary><c>change-multi</c>, measured on fzf 0.76.0 (WSL, tmux, 2026-12-21) under <c>-m</c> with one item marked, through <c>FZF_SELECT_COUNT</c>.</summary>
[TestClass]
public sealed class FzfChangeMultiActionTests
{
    [TestMethod]
    [DataRow(null, int.MaxValue, 1)]
    [DataRow("", int.MaxValue, 1)]
    [DataRow("x", int.MaxValue, 1)]
    [DataRow("-1", int.MaxValue, 1)]
    [DataRow("1", 1, 0)]
    [DataRow("0", 0, 0)]
    public async Task Execute_SetsTheLimit_ClearingTheMarksWhenItDiffers(string? argument, int limit, int marked)
    {
        TransformHarness harness = new();
        harness.Selection.Select(FakeSettingsFinder.Item(0, "a"));

        await harness.Run("change-multi", argument);

        Assert.AreEqual(limit, harness.Selection.Multi);
        Assert.AreEqual(marked, harness.Selection.MarkedCount);
    }
}
