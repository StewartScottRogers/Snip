using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Process.Running;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Finder.Execution;

/// <summary>What <c>reload</c> keeps and shows, measured on fzf 0.76.0 (WSL, pseudo-terminal, 2026-12-21).</summary>
[TestClass]
public sealed class FzfReloadsTests
{
    private readonly CommandScript commands = new();

    [TestMethod]
    [DataRow("--track --id-nth=..", "reload", "c")]
    [DataRow("--track --id-nth=..", "reload-sync", "c")]
    [DataRow("--no-track", "reload", "z")]
    [DataRow("--track", "reload", "z")]
    public async Task Reload_KeepsTheCursorOnTheSameItemWhenTracked_ElseOnItsPosition(string options, string action, string expected)
    {
        commands.OnRun = (_, _) => CommandScript.Printing("x", "y", "z", "c", "d", "e");
        FinderRun run = Start([.. options.Split(' '), $"--bind=ctrl-t:{action}(list)"]);
        await run.SeesAsync("5/5");
        run.Press(Keys.Up, Keys.Up);
        await run.SeesCurrentAsync("c");

        run.Press(Keys.Ctrl('t'));
        await run.SeesAsync("6/6");
        await run.SeesCurrentAsync(expected);
        run.Press(Keys.Enter);

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual(expected + "\n", run.Output);
        FzfProcessRequest request = commands.Requests.Single();
        Assert.AreEqual(FzfInputMode.None, request.StandardInputMode);
        Assert.AreEqual(FzfOutputMode.Discard, request.StandardError);
        Assert.AreEqual("3", request.Environment.Single(variable => variable.Key == "FZF_POS").Value);
    }

    [TestMethod]
    public async Task Reload_KeepsTheOldItemsUntilTheFirstNewOne()
    {
        TaskCompletionSource<FzfProcessResult> ending = new(TaskCreationOptions.RunContinuationsAsynchronously);
        commands.OnRun = (_, _) => ending.Task;
        FinderRun run = Start(["--bind=ctrl-t:reload(list)"]);
        await run.SeesAsync("5/5");

        run.Press(Keys.Ctrl('t'));
        await run.Terminal.WhenReadAsync(1);
        await run.SeesAsync("5/5", "e");
        ending.SetResult(FzfProcessResult.Exited(0, "new\n"));

        await run.SeesAsync("1/1", "new");
    }

    [TestMethod]
    public async Task Reload_ThenWait_HoldsTheRestBackUntilTheNewResults()
    {
        commands.OnRun = (_, _) => CommandScript.Printing("new");
        FinderRun run = Start(["--bind=ctrl-t:reload(list)+wait+accept"]);
        await run.SeesAsync("5/5");

        run.Press(Keys.Ctrl('t'));

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("new\n", run.Output);
    }

    [TestMethod]
    public async Task Reload_ACommandThatFails_SaysSoUntilTheNextReloadIsAskedFor()
    {
        commands.OnRun = (_, _) => Task.FromResult(FzfProcessResult.Exited(1));
        FinderRun run = Start(["--bind=ctrl-t:reload(false),ctrl-y:reload(list {})"]);
        await run.SeesAsync("5/5");

        run.Press(Keys.Ctrl('t'));

        // The message can show before the old items have gone, and the second command would run on one of those.
        await run.Terminal.SeesAsync(screen => screen.Frame.ToString().Contains("[Command failed: false]") && IsListEmpty(screen.Frame));
        run.Press(Keys.Ctrl('y'));

        // Nothing is under the cursor, so the second command never runs.
        await run.SeesAsync(" 0/0 ");
        Assert.HasCount(1, commands.Requests);
    }

    [TestMethod]
    public async Task Reload_AskedForTwiceInARound_RunsOnlyTheLast()
    {
        commands.OnRun = (command, _) => CommandScript.Printing(command);
        FinderRun run = Start(["--bind=ctrl-t:reload(first)+reload(second)"]);
        await run.SeesAsync("5/5");

        run.Press(Keys.Ctrl('t'));

        await run.SeesAsync("1/1", "second");
        CollectionAssert.AreEqual(new[] { "second" }, commands.Commands.ToArray());
    }

    [TestMethod]
    public async Task Reload_InARoundThatEndsTheFinder_NeverRuns()
    {
        FinderRun run = Start(["--bind=ctrl-t:reload(list {f})+accept"]);
        await run.SeesAsync("5/5");

        run.Press(Keys.Ctrl('t'));

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("a\n", run.Output);
        Assert.IsEmpty(commands.Requests);
        Assert.IsEmpty(run.TemporaryFiles.Kept);
        Assert.AreEqual(1, run.TemporaryFiles.Written);
    }

    [TestMethod]
    public async Task Reload_WhileAnotherRuns_StartsOnlyOnceThatHasGone()
    {
        IReadOnlyList<string> endedBefore = [];
        TaskCompletionSource started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        commands.OnRun = (command, token) =>
        {
            if (command.StartsWith("slow", StringComparison.Ordinal))
            {
                started.SetResult();
                return CommandScript.UntilKilledAsync(token);
            }

            endedBefore = commands.Ended;
            return CommandScript.Printing("new");
        };
        FinderRun run = Start(["--bind=ctrl-t:reload(slow {f}),ctrl-y:reload(quick)"]);
        await run.SeesAsync("5/5");

        run.Press(Keys.Ctrl('t'));
        await started.Task.WaitAsync(FinderRun.Patience);
        run.Press(Keys.Ctrl('y'));

        await run.SeesAsync("1/1", "new");
        Assert.HasCount(1, endedBefore);
        Assert.IsEmpty(run.TemporaryFiles.Kept);
    }

    [TestMethod]
    public async Task Become_WhileAReloadRuns_EndsTheReloadFirst()
    {
        IReadOnlyList<string> endedBefore = [];
        TaskCompletionSource started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        commands.OnRun = (command, token) =>
        {
            if (command == "slow")
            {
                started.SetResult();
                return CommandScript.UntilKilledAsync(token);
            }

            endedBefore = commands.Ended;
            return CommandScript.Printing();
        };
        FinderRun run = Start(["--bind=ctrl-t:reload(slow),ctrl-y:become(vi)"]);
        await run.SeesAsync("5/5");

        run.Press(Keys.Ctrl('t'));
        await started.Task.WaitAsync(FinderRun.Patience);
        run.Press(Keys.Ctrl('y'));

        Assert.AreEqual(0, await run.EndsAsync());
        CollectionAssert.AreEqual(new[] { "slow" }, endedBefore.ToArray());
    }

    // The list is every row above the counter and the prompt.
    private static bool IsListEmpty(ScreenFrame frame) => Enumerable.Range(0, frame.Size.Rows - 2).All(row => string.IsNullOrWhiteSpace(frame.RowText(row)));

    private FinderRun Start(string[] arguments) => FinderRun.Executing(["a", "b", "c", "d", "e"], arguments, commands);
}
