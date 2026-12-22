using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Process.Running;
using static Snip.Fzf.Finder.Settings.SettingsRun;

namespace Snip.Fzf.Finder.Settings;

[TestClass]
public sealed class FzfSettingsPartTests
{
    [TestMethod]
    public async Task TransformPrompt_ItsOutput_IsThePrompt()
    {
        ScriptedProcessRunner commands = new ScriptedProcessRunner().Respond(FzfProcessResult.Exited(0, "new> \n"));
        FinderRun run = Running(commands, "--bind=ctrl-t:transform-prompt(name {q})");
        await run.SeesAsync("4/4");

        run.Press(Keys.Ctrl('t'));

        await run.SeesAsync("new> ");
        CollectionAssert.AreEqual(new[] { "-c", "name ''" }, commands.Requests[0].CommandLine.Arguments.ToArray());
    }

    [TestMethod]
    public async Task Transform_ItsOutput_IsRunAsActions()
    {
        ScriptedProcessRunner commands = new ScriptedProcessRunner().Respond(FzfProcessResult.Exited(0, "change-header(H)+up"));
        FinderRun run = Running(commands, "--bind=ctrl-t:transform(what)");
        await run.SeesAsync("4/4");

        run.Press(Keys.Ctrl('t'));

        await run.SeesAsync("  H ");
        await run.SeesCurrentAsync("beta two");
    }

    [TestMethod]
    public async Task BgTransformFooter_ItsOutput_IsShownWhenTheCommandEnds()
    {
        ScriptedProcessRunner commands = new ScriptedProcessRunner().Respond(FzfProcessResult.Exited(0, "bg\ntwo\n"));
        FinderRun run = Running(commands, "--bind=ctrl-t:bg-transform-footer(what)");
        await run.SeesAsync("4/4");

        run.Press(Keys.Ctrl('t'));

        await run.SeesAsync("  bg ", "  two ");
    }

    [TestMethod]
    public async Task BgTransform_AnAcceptAction_EndsTheFinder()
    {
        ScriptedProcessRunner commands = new ScriptedProcessRunner().Respond(FzfProcessResult.Exited(0, "accept"));
        FinderRun run = Running(commands, "--bind=ctrl-t:bg-transform(what)");
        await run.SeesAsync("4/4");

        run.Press(Keys.Ctrl('t'));

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("alpha one\n", run.Output);
    }

    [TestMethod]
    public async Task Accept_WhileABackgroundCommandRuns_KillsIt()
    {
        ScriptedProcessRunner commands = new ScriptedProcessRunner().RespondUntilCancelled();
        FinderRun run = Running(commands, "--bind=ctrl-t:bg-transform-prompt(slow)");
        await run.SeesAsync("4/4");
        run.Press(Keys.Ctrl('t'), Keys.Enter);

        Assert.AreEqual(0, await run.EndsAsync());

        Assert.AreEqual("alpha one\n", run.Output);
    }

    internal static FinderRun Running(ScriptedProcessRunner commands, params string[] arguments) =>
        FinderRun.With([new CommandServices(), .. Parts()], Lines, arguments, commands);
}
