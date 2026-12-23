using System.Text;
using Snip.Fzf.Finder.Execution;
using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Finder.Settings;
using Snip.Fzf.Process.Running;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Finder.Signals;

/// <summary>Signals sent to a finder that is shown: what fzf 0.76.0 did on SIGTERM, SIGHUP and SIGINT under <c>script</c> (WSL, 2026-12-22).</summary>
[TestClass]
public sealed class FzfSignalPartTests
{
    private const string ModesOff = "\u001b[?1000l\u001b[?1002l\u001b[?1006l\u001b[?2004l\u001b[?25h";
    private const string LeaveScreen = "\u001b[0m\u001b[?1049l";

    private readonly ScriptedEndSignals signals = new();
    private readonly CommandScript commands = new();

    // The seam tells SIGTERM and SIGHUP apart from an interrupt only.
    [TestMethod]
    [DataRow("SIGTERM or SIGHUP")]
    [DataRow("SIGINT")]
    public async Task Signal_WhileTheFinderIsShown_EndsItWith130AndLeavesTheScreen(string signal)
    {
        FinderRun run = Start();
        await run.SeesAsync("2/2");

        Raise(signal);

        Assert.AreEqual(130, await run.EndsAsync());
        Assert.AreEqual(string.Empty, run.Output);
        string written = string.Concat(run.Terminal.Script.Writes.Select(write => Encoding.UTF8.GetString(write.Bytes)));
        StringAssert.EndsWith(written, LeaveScreen + ModesOff);
        Assert.IsFalse(run.Terminal.Script.IsRawMode);
        Assert.IsFalse(run.Terminal.Read(screen => screen.IsAlternateScreenActive));
        Assert.IsFalse(signals.IsWatched);
    }

    // Measured in a container on 2026-12-23: a signal 0.2 s after the start ends fzf with 130 after its half second, all restored.
    [TestMethod]
    [DataRow("SIGTERM or SIGHUP")]
    [DataRow("SIGINT")]
    public async Task Signal_WhileTheTerminalIsAskedAtStartup_EndsTheFinderWith130AndLeavesTheScreen(string signal)
    {
        ObservedTerminal terminal = FinderRun.ScreenOf(40, 10);
        terminal.FullScreenAnswers = [];
        FinderRun run = FinderRun.With([new FzfSignalPart(signals)], ["a", "b"], [], terminal);
        await terminal.SeesAsync(_ => terminal.Script.Writes.Count == 2);

        Raise(signal);
        await run.Clock.ElapseAsync(TimeSpan.FromMilliseconds(500));

        Assert.AreEqual(130, await run.EndsAsync());
        string written = string.Concat(terminal.Script.Writes.Select(write => Encoding.UTF8.GetString(write.Bytes)));
        StringAssert.EndsWith(written, LeaveScreen + ModesOff);
        Assert.IsFalse(terminal.Script.IsRawMode);
    }

    [TestMethod]
    [DataRow("execute(slow)")]
    [DataRow("execute-silent(slow)")]
    [DataRow("transform-prompt(slow)")]
    public async Task Interrupt_WhileACommandRuns_IsTheCommandsAndLeavesTheFinderRunning(string action)
    {
        TaskCompletionSource<FzfProcessResult> ending = await RunSlowCommandAsync(action, out FinderRun run);

        signals.Interrupt();
        ending.SetResult(FzfProcessResult.Exited(0, "b\n"));
        run.Press(Keys.Enter);

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("a\n", run.Output);
    }

    [TestMethod]
    public async Task Interrupt_OnceTheCommandHasEnded_EndsTheFinder()
    {
        FinderRun run = Start("--bind=ctrl-t:execute-silent(quick)+change-prompt(ran> )");
        await run.SeesAsync("2/2");
        run.Press(Keys.Ctrl('t'));
        await run.SeesAsync("ran>");

        signals.Interrupt();

        Assert.AreEqual(130, await run.EndsAsync());
    }

    // fzf waits for the command too (measured).
    [TestMethod]
    public async Task Terminate_WhileACommandRuns_EndsTheFinderAfterTheCommand()
    {
        TaskCompletionSource<FzfProcessResult> ending = await RunSlowCommandAsync("execute(slow)", out FinderRun run);

        signals.Terminate();
        ending.SetResult(FzfProcessResult.Exited(0));

        Assert.AreEqual(130, await run.EndsAsync());
        Assert.IsFalse(run.Terminal.Read(screen => screen.IsAlternateScreenActive));
    }

    [TestMethod]
    public async Task AFinderThatNeverShows_LeavesTheSignalsAlone()
    {
        FinderRun run = Start("--select-1", "--query=b");

        Assert.AreEqual(0, await run.EndsAsync());

        Assert.IsFalse(signals.IsWatched);
    }

    [TestMethod]
    public void ThePartIsOneOfTheFindersOwn() =>
        Assert.HasCount(1, FzfFinderPartAttribute.CreateParts(typeof(FzfSignalPart).Assembly).OfType<FzfSignalPart>().ToArray());

    private void Raise(string signal)
    {
        if (signal == "SIGINT")
        {
            signals.Interrupt();
        }
        else
        {
            signals.Terminate();
        }
    }

    /// <summary>Starts a finder and, by <c>ctrl-t</c>, a command that runs until the result is set.</summary>
    private Task<TaskCompletionSource<FzfProcessResult>> RunSlowCommandAsync(string action, out FinderRun run)
    {
        FinderRun started = run = Start($"--bind=ctrl-t:{action}");
        return WaitAsync();

        async Task<TaskCompletionSource<FzfProcessResult>> WaitAsync()
        {
            TaskCompletionSource isRunning = new(TaskCreationOptions.RunContinuationsAsynchronously);
            TaskCompletionSource<FzfProcessResult> ending = new(TaskCreationOptions.RunContinuationsAsynchronously);
            commands.OnRun = (_, _) =>
            {
                isRunning.SetResult();
                return ending.Task;
            };
            await started.SeesAsync("2/2");
            started.Press(Keys.Ctrl('t'));
            await isRunning.Task.WaitAsync(FinderRun.Patience);
            return ending;
        }
    }

    private FinderRun Start(params string[] arguments) =>
        FinderRun.With([new FzfSignalPart(signals), new FzfExecutionPart(), new FzfSettingsPart()], ["a", "b"], arguments, commands);
}
