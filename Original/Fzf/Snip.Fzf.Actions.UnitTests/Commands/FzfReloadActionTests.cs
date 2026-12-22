namespace Snip.Fzf.Actions.Commands;

/// <summary><c>reload</c> and <c>reload-sync</c>, measured on fzf 0.76.0 under tmux (2026-12-21).</summary>
[TestClass]
public sealed class FzfReloadActionTests
{
    [TestMethod]
    [DataRow("reload(grep {q})", "forget failure|reload: grep ''")]
    [DataRow("reload-sync:grep {1}", "forget failure|reload at end: grep 'a'")]
    [DataRow("reload(one)+reload(two)", "forget failure|reload: one|forget failure|reload: two")]
    public async Task ExecuteAsync_RunnableCommand_AsksForTheExpandedCommand(string actions, string expected)
    {
        CommandHarness harness = new(actions);

        await harness.PressAsync();

        Assert.AreEqual(expected, harness.Requests);
        Assert.IsTrue(harness.Selection.IsTrackBlocked);
    }

    [TestMethod]
    public async Task ExecuteAsync_FilePlaceholder_LeavesTheFileToTheFinder()
    {
        CommandHarness harness = new("reload(cat {f})");

        await harness.PressAsync();

        Assert.AreEqual("a 1\n", harness.Finder.Files["file1"]);
        harness.Finder.Reloads[0].Command.Dispose();
        Assert.IsEmpty(harness.Finder.Files);
    }

    [TestMethod]
    [DataRow("reload(cat {f})")]
    [DataRow("reload-sync(cat {f})")]
    public async Task ExecuteAsync_NothingMatches_OnlyForgetsTheLastFailure(string actions)
    {
        CommandHarness harness = new(actions);
        harness.Finder.List();

        await harness.PressAsync();

        Assert.AreEqual("forget failure", harness.Requests);
        Assert.IsEmpty(harness.Finder.Files);
        Assert.IsFalse(harness.Selection.IsTrackBlocked);
    }
}
