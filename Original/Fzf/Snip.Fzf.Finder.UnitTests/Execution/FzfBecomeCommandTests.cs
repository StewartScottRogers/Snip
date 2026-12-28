using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Process.Running;

namespace Snip.Fzf.Finder.Execution;

/// <summary>Exit codes and error text measured on fzf 0.76.0 (WSL, 2026-12-21).</summary>
[TestClass]
public sealed class FzfBecomeCommandTests
{
    private readonly CommandScript commands = new();
    private readonly ObservedTerminal terminal = FinderRun.ScreenOf(40, 10);

    [TestMethod]
    [DataRow(0)]
    [DataRow(3)]
    [DataRow(126)]
    [DataRow(127)]
    public async Task Become_RunsTheCommandOnTheRestoredTerminal_AndExitsWithItsCode(int exitCode)
    {
        bool wasRestored = false;
        commands.OnRun = (_, _) =>
        {
            wasRestored = !terminal.Script.IsRawMode && !terminal.Read(screen => screen.IsAlternateScreenActive);
            return Task.FromResult(FzfProcessResult.Exited(exitCode));
        };
        FinderRun run = FinderRun.Executing(["a", "b"], ["--bind=ctrl-t:become(vi {} {q})+put(never)"], commands, terminal);
        await run.SeesAsync("2/2");

        run.Press(Keys.Of('b'), Keys.Ctrl('t'));

        Assert.AreEqual(exitCode, await run.EndsAsync());
        Assert.IsTrue(wasRestored);
        Assert.AreEqual(string.Empty, run.Output);
        Assert.AreEqual(string.Empty, run.Errors);
        FzfProcessRequest request = commands.Requests.Single();
        StringAssert.EndsWith(CommandScript.TextOf(request), " 'b'");
        Assert.AreEqual(FzfInputMode.Terminal, request.StandardInputMode);
        Assert.AreEqual(FzfOutputMode.Inherit, request.StandardOutput);
        Assert.AreEqual(FzfOutputMode.Inherit, request.StandardError);
        Assert.IsTrue(request.ReplacesFinder);
        Assert.AreEqual("b", request.Environment.Single(variable => variable.Key == "FZF_QUERY").Value);
    }

    [TestMethod]
    public async Task Become_AShellThatCannotStart_SaysWhyAndExits127()
    {
        commands.OnRun = (_, _) => Task.FromResult(FzfProcessResult.NotStarted("exec: \"nosuch\": executable file not found in $PATH"));
        FinderRun run = FinderRun.Executing(["a"], ["--with-shell=nosuch -c", "--bind=ctrl-t:become(x)"], commands, terminal);
        await run.SeesAsync("1/1");

        run.Press(Keys.Ctrl('t'));

        Assert.AreEqual(127, await run.EndsAsync());
        Assert.AreEqual("fzf (become): exec: \"nosuch\": executable file not found in $PATH\n", run.Errors);
    }
}
