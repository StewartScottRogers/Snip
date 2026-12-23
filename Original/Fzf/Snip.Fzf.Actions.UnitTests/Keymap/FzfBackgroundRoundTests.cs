using Snip.Fzf.Actions.Transform;

namespace Snip.Fzf.Actions.Keymap;

/// <summary>
/// A finished <c>bg-transform</c> run as a round, as the finder runs each entry of
/// <see cref="FzfBackgroundTransforms.Finished"/>. Measured on fzf 0.76.0 (Linux, under <c>script</c>, 2026-12-22).
/// </summary>
[TestClass]
public sealed class FzfBackgroundRoundTests
{
    // fzf's change:execute-silent(echo changed:{q}) logs "changed:a", once.
    [TestMethod]
    public async Task BgTransform_ThatChangesTheQuery_RaisesChange()
    {
        TransformHarness harness = new TransformHarness("--bind", "ctrl-x:bg-transform[cmd],change:put(!)").Printing("change-query(a)");

        Assert.AreEqual(FzfDispatchOutcome.Completed, await PressAndFinish(harness));
        Assert.AreEqual("a!", harness.Query.Editor.Text);
    }

    // Under --print-query fzf prints the query and "a x".
    [TestMethod]
    [DataRow("trigger(f2)+put(n)", "")]
    [DataRow("trigger(f2,f3)+put(n)", "zz")]
    public async Task BgTransform_ThatTriggersTheEndOfTheFinder_EndsTheRound(string output, string expectedQuery)
    {
        TransformHarness harness = new TransformHarness("--bind", "ctrl-x:bg-transform[cmd],f2:accept,f3:put(zz)+put(n)").Printing(output);

        Assert.AreEqual(FzfDispatchOutcome.Stopped, await PressAndFinish(harness));
        Assert.AreEqual(expectedQuery, harness.Query.Editor.Text);
    }

    private static async Task<FzfDispatchOutcome> PressAndFinish(TransformHarness harness)
    {
        await harness.Press("ctrl-x");
        harness.Background.StartQueued();
        FzfFinishedTransform finished = await harness.Background.Finished.ReadAsync();
        return await harness.Dispatcher.DispatchBackgroundResultAsync(token => harness.Background.ApplyAsync(finished, token), CancellationToken.None);
    }
}
