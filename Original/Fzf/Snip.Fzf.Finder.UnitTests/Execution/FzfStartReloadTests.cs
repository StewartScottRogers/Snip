using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Process.Running;

namespace Snip.Fzf.Finder.Execution;

/// <summary>A <c>reload</c> bound to <c>start</c> gives the first candidates, as fzf 0.76.0 did in WSL on a pseudo-terminal (2026-12-22).</summary>
[TestClass]
public sealed class FzfStartReloadTests
{
    private readonly CommandScript commands = new();

    [TestMethod]
    [DataRow("start:reload(list)", "list")]
    [DataRow("start:reload-sync(list)", "list")]
    [DataRow("start:reload(one)+reload(two)", "two")]
    [DataRow("start:reload(echo [{}] [{q}] [{n}] [{+}])", "echo [] ['it'\\''s'] [] []")]
    public async Task Reload_OnStart_IsReadInPlaceOfTheFirstCandidates(string binding, string command)
    {
        commands.OnRun = (_, _) => CommandScript.Printing("it's new");
        ScriptedCandidates standardInput = new();
        FinderRun run = FinderRun.With([new FzfExecutionPart()], standardInput, ["--query=it's", "--bind=" + binding], commands);
        await run.SeesAsync("1/1", "it's new");

        run.Press(Keys.Enter);

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("it's new\n", run.Output);
        FzfProcessRequest request = commands.Requests.Single();
        Assert.AreEqual(command, CommandScript.TextOf(request));
        Assert.AreEqual("it's", request.Environment.Single(variable => variable.Key == "FZF_QUERY").Value);
    }

    // The finder shows only once the candidates are read, so an action of start could never have run the command.
    [TestMethod]
    [DataRow("--select-1")]
    [DataRow("--sync")]
    public async Task Reload_OnStart_IsReadBeforeTheFinderShows(string option)
    {
        commands.OnRun = (_, _) => CommandScript.Printing("only");
        FinderRun run = FinderRun.With([new FzfExecutionPart()], new ScriptedCandidates(), [option, "--bind=start:reload(list)"], commands);
        run.Press(Keys.Enter);

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("only\n", run.Output);
    }

    [TestMethod]
    public async Task OtherActionsOfStart_StillRun()
    {
        commands.OnRun = (_, _) => CommandScript.Printing("one", "two");
        FinderRun run = FinderRun.With([new FzfExecutionPart()], new ScriptedCandidates(), ["--bind=start:reload(list)+change-query(w)"], commands);

        await run.SeesAsync("> w", "1/2", "two");
        run.Interrupt();

        Assert.AreEqual(130, await run.EndsAsync());
        Assert.HasCount(1, commands.Requests);
    }

    [TestMethod]
    [DataRow("start:reload(x)", true)]
    [DataRow("start:up+reload-sync(x)", true)]
    [DataRow("start:transform(x)", true)]
    [DataRow("start:transform-query(x)", false)]
    [DataRow("load:reload(x)", false)]
    [DataRow("start:up", false)]
    public void DecidesCandidates_IsAReloadOrTransformOfStart(string binding, bool expected) =>
        Assert.AreEqual(expected, FzfStartReload.DecidesCandidates(FinderRun.OptionsOf("--bind=" + binding)));

    [TestMethod]
    public async Task AnEmptyReloadOnStart_LeavesTheCandidates()
    {
        FinderRun run = FinderRun.With([new FzfExecutionPart()], ["a"], ["--bind=start:reload()"], commands);

        await run.SeesAsync("1/1");
        run.Interrupt();

        Assert.AreEqual(130, await run.EndsAsync());
        Assert.IsEmpty(commands.Requests);
    }
}
