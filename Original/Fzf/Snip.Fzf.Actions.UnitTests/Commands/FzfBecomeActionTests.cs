using Snip.Fzf.Actions.Keymap;

namespace Snip.Fzf.Actions.Commands;

/// <summary><c>become</c>, measured on fzf 0.76.0 under tmux (2026-12-21).</summary>
[TestClass]
public sealed class FzfBecomeActionTests
{
    [TestMethod]
    public async Task ExecuteAsync_RunnableCommand_AsksForItAndRunsNothingAfter()
    {
        CommandHarness harness = new("become(echo {})+execute-silent(after)");
        harness.Finder.Query = "b";

        FzfDispatchOutcome outcome = await harness.PressAsync();

        Assert.AreEqual("become (query 'b'): echo 'a 1'", harness.Requests);
        Assert.AreEqual(FzfDispatchOutcome.Stopped, outcome);
    }

    [TestMethod]
    public async Task ExecuteAsync_FilePlaceholder_KeepsTheFileForTheCommand()
    {
        CommandHarness harness = new("become(cat {f})");

        await harness.PressAsync();

        Assert.AreEqual("a 1\n", harness.Finder.Files["file1"]);
    }

    [TestMethod]
    public async Task ExecuteAsync_NothingMatches_GoesOnWithTheNextAction()
    {
        CommandHarness harness = new("become(cat {f})+execute-silent(after)");
        harness.Finder.List();

        FzfDispatchOutcome outcome = await harness.PressAsync();

        Assert.AreEqual("silent: after", harness.Requests);
        Assert.AreEqual(FzfDispatchOutcome.Completed, outcome);
        Assert.IsEmpty(harness.Finder.Files);
    }
}
