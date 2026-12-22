using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Process.Running;

namespace Snip.Fzf.Finder.Settings;

// fzf 0.76.0 (tmux 40x10, 2026-12-21): the first line replaces the counter, and moving the query cursor runs nothing.
[TestClass]
public sealed class FzfInfoCommandTests
{
    private const string Line = " ─────────────────────────────────";

    [TestMethod]
    public async Task InfoCommand_ItsFirstLine_TakesTheCountersPlace()
    {
        ScriptedProcessRunner commands = Saying("<4/4>\r\nmore");
        FinderRun run = FzfSettingsPartTests.Running(commands, "--info-command=count {q}");

        await run.SeesAsync("  <4/4> ─", "delta four");

        FzfProcessRequest last = commands.Requests[^1];
        CollectionAssert.AreEqual(new[] { "-c", "count ''" }, last.CommandLine.Arguments.ToArray());
        Assert.AreEqual("4/4", last.Environment.Single(variable => variable.Key == "FZF_INFO").Value);
        Assert.AreEqual(FzfOutputMode.Discard, last.StandardError);
    }

    [TestMethod]
    public async Task InfoCommand_RunsAgainForTheCursorAndTheQueryButNotTheQueryCursor()
    {
        ScriptedProcessRunner commands = new();
        for (int count = 1; count <= 20; count++)
        {
            commands.Respond(FzfProcessResult.Exited(0, $"run {count}."));
        }

        FinderRun run = FzfSettingsPartTests.Running(commands, "--info-command=count");
        await run.SeesAsync("  run ", "delta four");
        int first = commands.Requests.Count;

        run.Press(Keys.Up);
        await run.SeesAsync($"  run {first + 1}.");

        run.Type("o");
        await run.Terminal.SeesAsync(screen => screen.Frame.ToString() is string shown && shown.Contains("> o", StringComparison.Ordinal) && !shown.Contains("gamma", StringComparison.Ordinal));
        int typed = commands.Requests.Count;
        Assert.IsGreaterThan(first + 1, typed);

        run.Press(Keys.Left, Keys.Up);
        await run.SeesAsync($"  run {typed + 1}.");
    }

    [TestMethod]
    public async Task ChangeInfoCommand_IsShownAtOnceAndEmptyBringsTheCounterBack()
    {
        ScriptedProcessRunner commands = Saying("hey");
        FinderRun run = FzfSettingsPartTests.Running(commands, "--bind=ctrl-t:change-info-command(say),ctrl-r:change-info-command()");
        await run.SeesAsync("  4/4" + Line);

        run.Press(Keys.Ctrl('t'));
        await run.SeesAsync("  hey" + Line);
        run.Press(Keys.Ctrl('r'));
        await run.SeesAsync("  4/4" + Line);
    }

    private static ScriptedProcessRunner Saying(string output)
    {
        ScriptedProcessRunner commands = new();
        for (int run = 0; run < 20; run++)
        {
            commands.Respond(FzfProcessResult.Exited(0, output));
        }

        return commands;
    }
}
