using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Process.Running;

namespace Snip.Fzf.Finder.Execution;

/// <summary>A <c>reload</c> bound to <c>start</c>, measured on fzf 0.76.0 (Linux, 2026-12-22).</summary>
[TestClass]
public sealed class FzfStartReloadTests
{
    private readonly CommandScript commands = new();

    [TestMethod]
    [DataRow("--bind=start:reload(one)", "one", "")]
    [DataRow("--bind=start:reload(one)+down+reload-sync(two)+up", "two", "down+up")]
    [DataRow("--bind=start:down", null, "down")]
    [DataRow("--bind=start:reload()", null, "")]
    [DataRow("--bind=ctrl-t:reload(one)", null, null)]
    public void TakeFrom_TakesTheLastReloadOfStart(string bind, string? expected, string? left)
    {
        FzfStartReload taken = FzfStartReload.TakeFrom(FzfBindings.From(FinderRun.OptionsOf(bind, "--bind=ctrl-y:reload(kept)")));

        Assert.AreEqual(expected, taken.Command);
        FzfBinding? start = taken.Bindings.Bindings.SingleOrDefault(binding => binding.Trigger == FzfBindingTrigger.Event("start"));
        Assert.AreEqual(left, start is null ? null : string.Join('+', start.Actions.Select(action => action.Name)));
        Assert.AreEqual("reload", taken.Bindings.Bindings[^1].Actions.Single().Name);
    }

    [TestMethod]
    public async Task StartReload_IsReadInPlaceOfTheFirstCandidates_WithTheQueryButNoItems()
    {
        commands.OnRun = (_, _) => CommandScript.Printing("new x");
        FinderRun run = FinderRun.Executing(["old x"], ["--query=x", "--bind=start:reload(echo {q} {n} {} {+}),load:accept"], commands);

        Assert.AreEqual(0, await run.EndsAsync());

        Assert.AreEqual("new x\n", run.Output);
        FzfProcessRequest request = commands.Requests.Single();
        Assert.AreEqual("echo 'x'   ", CommandScript.TextOf(request));
        Assert.AreEqual("x", ValueOf(request, "FZF_QUERY"));
        Assert.AreEqual("start", ValueOf(request, "FZF_ACTION"));
        Assert.AreEqual("0", ValueOf(request, "FZF_LINES"));
    }

    [TestMethod]
    public async Task StartReload_UnderSelect1_SettlesTheFinderBeforeItIsShown()
    {
        commands.OnRun = (_, _) => CommandScript.Printing("only");
        FinderRun run = FinderRun.Executing(["a", "b"], ["-1", "--bind=start:reload(list {f})"], commands);

        Assert.AreEqual(0, await run.EndsAsync());

        Assert.AreEqual("only\n", run.Output);
        Assert.IsEmpty(run.Terminal.Script.Writes);
        Assert.IsEmpty(run.TemporaryFiles.Kept);
        Assert.AreEqual(1, run.TemporaryFiles.Written);
    }

    [TestMethod]
    public async Task StartReload_StillRunningWhenTheFinderEnds_IsKilledFirst()
    {
        TaskCompletionSource started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        commands.OnRun = (_, token) =>
        {
            started.SetResult();
            return CommandScript.UntilKilledAsync(token);
        };
        FinderRun run = FinderRun.Executing(["a"], ["--bind=start:reload(slow)"], commands);
        await started.Task.WaitAsync(FinderRun.Patience);

        run.Interrupt();

        Assert.AreEqual(130, await run.EndsAsync());
        CollectionAssert.AreEqual(new[] { "slow" }, commands.Ended.ToArray());
    }

    private static string ValueOf(FzfProcessRequest request, string name) => request.Environment.Single(variable => variable.Key == name).Value;
}
