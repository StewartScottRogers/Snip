namespace Snip.Fzf.Actions.Preview;

/// <summary>
/// Where a preview starts, on the line <c>a 1</c> in a window of 12 lines. fzf 0.76.0 (tmux, 2026-12-21) showed line 33 first
/// for <c>+40-3/3</c> and line 37 under the header for <c>~3,+{2}+40/2</c>.
/// </summary>
[TestClass]
public sealed class FzfPreviewWindowScrollStartTests
{
    [TestMethod]
    [DataRow("right", 0)]
    [DataRow("+40-3/3", 32)]
    [DataRow("~3,+{2}+40/2", 36)]
    [DataRow("+{2}+9", 9)]
    [DataRow("+{n}+9", 8)]
    [DataRow("+40-/3", 35)]
    [DataRow("+5-9", 0)]
    [DataRow("~20,+30/2", 29)]
    [DataRow("+99999999999999999999+7", 6)]
    [DataRow("+30/99999999999999999999", 29)]
    [DataRow("+9999999999", int.MaxValue)]
    public void Refresh_ScrollExpression_StartsThere(string layout, int expected)
    {
        PreviewHarness harness = new("--preview=seq", "--preview-window=" + layout);

        Assert.AreEqual(expected, harness.Screen.Runs[0].ScrollOffset);
    }

    [TestMethod]
    [DataRow("+{1}+9", 8)]
    public void Refresh_FieldIsNotANumber_CountsNothing(string layout, int expected)
    {
        PreviewHarness harness = new("--preview=seq", "--preview-window=" + layout);

        Assert.AreEqual(expected, harness.Screen.Runs[0].ScrollOffset);
    }

    [TestMethod]
    public async Task Refresh_NothingMatches_CountsNoField()
    {
        PreviewHarness harness = new("--preview=seq", "--preview-window=+{2}+9");
        harness.Finder.List();

        Assert.AreEqual("run seq at 8", await harness.RunAsync("refresh-preview"));
    }
}
