using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Process.Running;

namespace Snip.Fzf.Actions.Transform;

/// <summary>
/// The <c>bg-transform*</c> actions and <c>bg-cancel</c>, measured on fzf 0.76.0 (Linux, WSL, tmux, 2026-12-21).
/// </summary>
[TestClass]
public sealed class FzfBackgroundTransformsTests
{
    [TestMethod]
    public async Task BgTransformPrompt_SetsThePrompt_OnlyOnceItsResultIsApplied()
    {
        TransformHarness harness = new TransformHarness("--bind", "ctrl-x:bg-transform-prompt(echo {q})").Printing("bg\ntwo\n", exitCode: 3);

        await harness.Press("ctrl-x");
        harness.Query.Editor.ChangeQuery("later");

        Assert.IsEmpty(harness.Runner.Requests);
        Assert.AreEqual("> ", harness.Finder.Prompt);
        Assert.AreEqual(FzfActionResult.Continue, await harness.ApplyNextFinished());
        Assert.AreEqual("bg", harness.Finder.Prompt);
        CollectionAssert.AreEqual(new[] { "echo ''" }, harness.Commands);
        Assert.IsTrue(harness.Runner.Requests[0].CommandLine.NewProcessGroup);
    }

    [TestMethod]
    public async Task BgTransform_RunsItsActions_PuttingTheKeyThatRanIt()
    {
        TransformHarness harness = new TransformHarness("--bind", "x:bg-transform(cmd)").Printing("change-prompt(no)+put\n");

        await harness.Press("x");
        await harness.Press("ctrl-a");
        await harness.ApplyNextFinished();

        Assert.AreEqual("no", harness.Finder.Prompt);
        Assert.AreEqual("x", harness.Query.Editor.Text);
    }

    [TestMethod]
    public async Task BgTransform_WithoutAnArgument_RunsAnEmptyCommand()
    {
        TransformHarness harness = new();

        await harness.Run("bg-transform", null);
        await harness.ApplyNextFinished();

        CollectionAssert.AreEqual(new[] { string.Empty }, harness.Commands);
    }

    [TestMethod]
    public async Task BgTransform_WhoseActionsEndTheFinder_SaysSo()
    {
        TransformHarness harness = new TransformHarness().Printing("accept");

        await harness.Run("bg-transform", "cmd");

        Assert.AreEqual(FzfActionResult.Stop, await harness.ApplyNextFinished());
    }

    [TestMethod]
    public async Task StartQueued_WithThreeOfAnActionRunning_KeepsOnlyTheLastOfTheRest()
    {
        TransformHarness harness = new();
        for (int press = 0; press < 3; press++)
        {
            harness.Runner.RespondUntilCancelled();
        }

        for (int press = 0; press < 6; press++)
        {
            harness.Query.Editor.ChangeQuery($"{press}");
            await harness.Run("bg-transform-prompt", "echo {q}{f}");
        }

        harness.Background.StartQueued();
        harness.Background.StartQueued();
        Assert.HasCount(2, harness.Finder.DeletedFiles);

        await WaitForCommands(harness, 3);
        await harness.Run("bg-cancel", null);
        for (int killed = 0; killed < 3; killed++)
        {
            await harness.Background.Finished.ReadAsync();
        }

        await harness.ApplyNextFinished();
        CollectionAssert.AreEquivalent(new[] { "echo '0'file:", "echo '1'file:", "echo '2'file:", "echo '5'file:" }, harness.Commands);
    }

    [TestMethod]
    public async Task BgCancel_KillsTheRunningCommand_AndIgnoresEveryEarlierResult()
    {
        TransformHarness harness = new();
        harness.Runner.RespondUntilCancelled();
        await harness.Run("bg-transform-prompt", "slow");
        harness.Background.StartQueued();
        await WaitForCommands(harness, 1);
        harness.Runner.Respond(FzfProcessResult.Exited(0, "late"));
        await harness.Run("bg-transform-ghost", "queued");

        await harness.Run("bg-cancel", null);
        await harness.ApplyNextFinished();
        await harness.ApplyNextFinished();

        Assert.AreEqual("> ", harness.Finder.Prompt);
        Assert.AreEqual("old", harness.Finder.Ghost);
        CollectionAssert.AreEqual(new[] { "slow", "queued" }, harness.Commands);
    }

    [TestMethod]
    public async Task ApplyAsync_RefusesNoTransform() =>
        await Assert.ThrowsExactlyAsync<ArgumentNullException>(async () => await new FzfBackgroundTransforms(new ScriptedProcessRunner()).ApplyAsync(null!, CancellationToken.None));

    private static async Task WaitForCommands(TransformHarness harness, int count)
    {
        while (harness.Runner.Requests.Count < count)
        {
            await Task.Yield();
        }
    }
}
