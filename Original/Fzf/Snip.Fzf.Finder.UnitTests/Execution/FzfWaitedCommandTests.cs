using System.Text;
using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Process.Running;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Finder.Execution;

/// <summary>
/// The bytes around <c>execute</c> and <c>execute-silent</c>, in the order fzf 0.76.0 writes them (measured in WSL on a
/// pseudo-terminal of 10 rows by 40 columns, 2026-12-21).
/// </summary>
[TestClass]
public sealed class FzfWaitedCommandTests
{
    private const string ModesOff = "\u001b[?1000l\u001b[?1002l\u001b[?1006l\u001b[?2004l\u001b[?25h";
    private const string ModesOn = "\u001b[?1000h\u001b[?1002h\u001b[?1006h\u001b[?2004h\u001b[0m";
    private const string EnterScreen = "\u001b[?1049h";
    private const string LeaveScreen = "\u001b[0m\u001b[?1049l";
    private const string FrameStart = "\u001b[?2026h\u001b[?7l\u001b[?25l";

    private readonly CommandScript commands = new();
    private readonly ObservedTerminal terminal = FinderRun.ScreenOf(40, 10);
    private IReadOnlyList<ScriptedWrite> before = [];
    private bool wasRaw = true;

    [TestMethod]
    public async Task Execute_FullScreen_LeavesTheScreenRunsTheCommandAndDrawsAgain()
    {
        commands.OnRun = NoteTerminal;
        FinderRun run = Start("--bind=ctrl-t:execute(vi {} {q})");
        await run.SeesAsync("3/3");

        run.Press(Keys.Ctrl('t'), Keys.Of('b'));
        await run.SeesAsync("> b", "1/3");

        Assert.IsFalse(wasRaw);
        Assert.AreEqual(ModesOff + LeaveScreen, TextOf(before.TakeLast(2)));
        ScriptedWrite[] after = [.. terminal.Script.Writes.Skip(before.Count)];
        Assert.AreEqual(EnterScreen + ModesOn, TextOf(after.Take(2)));
        StringAssert.StartsWith(TextOf(after.Skip(2)), FrameStart + "\u001b[H\u001b[0m\u001b[J");
        FzfProcessRequest request = commands.Requests.Single();
        Assert.AreEqual("vi 'a' ''", CommandScript.TextOf(request));
        Assert.AreEqual(FzfInputMode.Terminal, request.StandardInputMode);
        Assert.AreEqual(FzfOutputMode.InheritOrTerminal, request.StandardOutput);
        Assert.AreEqual(FzfOutputMode.InheritOrTerminal, request.StandardError);
        Assert.AreEqual("ctrl-t", request.Environment.Single(variable => variable.Key == "FZF_KEY").Value);
    }

    [TestMethod]
    public async Task Execute_WithHeight_GivesAnEmptyAlternateScreenAndComesBackToItsLines()
    {
        commands.OnRun = NoteTerminal;
        terminal.Script.Enqueue(new FzfCursorPositionEvent(2, 0), new FzfCursorPositionEvent(2, 0), new FzfCursorPositionEvent(2, 0));
        FinderRun run = Start("--height=5", "--bind=ctrl-t:execute(vi)");
        await run.SeesAsync("3/3");

        run.Press(Keys.Ctrl('t'), Keys.Of('b'));
        await run.SeesAsync("> b", "1/3");

        Assert.IsFalse(wasRaw);
        Assert.AreEqual(ModesOff + EnterScreen + "\u001b[H", TextOf(before.TakeLast(3)));
        ScriptedWrite[] after = [.. terminal.Script.Writes.Skip(before.Count)];
        Assert.AreEqual(LeaveScreen + ModesOn, TextOf(after.Take(2)));
        StringAssert.StartsWith(TextOf(after.Skip(2)), FrameStart + "\r\u001b[0m\u001b[J");
        Assert.IsFalse(terminal.Read(screen => screen.IsAlternateScreenActive));
    }

    [TestMethod]
    public async Task Execute_AskedForByStart_RunsBeforeTheFirstKeyIsRead()
    {
        commands.OnRun = NoteTerminal;
        FinderRun run = Start("--no-mouse", "--bind=start:execute(vi)");

        run.Type("b");
        await run.SeesAsync("> b", "1/3");
        run.Press(Keys.Enter);

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("b\n", run.Output);
        Assert.AreEqual("\u001b[?2004l\u001b[?25h" + LeaveScreen, TextOf(before.TakeLast(2)));
    }

    [TestMethod]
    public async Task Execute_AShellThatCannotStart_IsIgnored()
    {
        commands.OnRun = (_, _) => Task.FromResult(FzfProcessResult.NotStarted("no shell"));
        FinderRun run = Start("--bind=ctrl-t:execute(vi)");
        await run.SeesAsync("3/3");

        run.Press(Keys.Ctrl('t'), Keys.Enter);

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("a\n", run.Output);
        AssertRestored();
    }

    [TestMethod]
    [DataRow("execute", false)]
    [DataRow("execute", true)]
    [DataRow("execute-silent", false)]
    public async Task Execute_ACommandThatFails_LeavesTheTerminalRestored(string action, bool isInterrupted)
    {
        TaskCompletionSource started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        commands.OnRun = (_, token) =>
        {
            started.SetResult();
            return isInterrupted ? CommandScript.UntilKilledAsync(token) : throw new IOException("broken");
        };
        FinderRun run = Start($"--bind=ctrl-t:{action}(vi)");
        await run.SeesAsync("3/3");

        run.Press(Keys.Ctrl('t'));
        await started.Task.WaitAsync(FinderRun.Patience);
        if (isInterrupted)
        {
            run.Interrupt();
            Assert.AreEqual(130, await run.EndsAsync());
        }
        else
        {
            await Assert.ThrowsExactlyAsync<IOException>(run.EndsAsync);
        }

        AssertRestored();
    }

    [TestMethod]
    public async Task ExecuteSilent_ThatEndsWithinASecond_WritesNothing()
    {
        commands.OnRun = NoteTerminal;
        FinderRun run = Start("--bind=ctrl-t:execute-silent(log {})");
        await run.SeesAsync("3/3");

        run.Press(Keys.Ctrl('t'));
        await terminal.WhenReadAsync(1);

        Assert.IsTrue(wasRaw);
        Assert.HasCount(before.Count, terminal.Script.Writes);
        FzfProcessRequest request = commands.Requests.Single();
        Assert.AreEqual("log 'a'", CommandScript.TextOf(request));
        Assert.AreEqual(FzfInputMode.None, request.StandardInputMode);
        Assert.AreEqual(FzfOutputMode.Discard, request.StandardOutput);
        Assert.AreEqual(FzfOutputMode.Discard, request.StandardError);
    }

    [TestMethod]
    public async Task ExecuteSilent_LongerThanASecond_LeavesRawModeButNotTheScreen()
    {
        TaskCompletionSource<FzfProcessResult> ending = new(TaskCreationOptions.RunContinuationsAsynchronously);
        commands.OnRun = async (command, token) =>
        {
            await NoteTerminal(command, token);
            return await ending.Task;
        };
        FinderRun run = Start("--bind=ctrl-t:execute-silent(log)");
        await run.SeesAsync("3/3");

        run.Press(Keys.Ctrl('t'), Keys.Of('b'));
        await run.Clock.ElapseAsync(TimeSpan.FromSeconds(1));
        await terminal.SeesAsync(_ => TextOf(terminal.Script.Writes.Skip(before.Count)) == ModesOff);
        ending.SetResult(FzfProcessResult.Exited(1));

        await run.SeesAsync("> b", "1/3");
        StringAssert.StartsWith(TextOf(terminal.Script.Writes.Skip(before.Count)), ModesOff + ModesOn + FrameStart + "\u001b[H");
        Assert.IsTrue(terminal.Script.IsRawMode);
    }

    private static string TextOf(IEnumerable<ScriptedWrite> writes) => string.Concat(writes.Select(write => Encoding.UTF8.GetString(write.Bytes)));

    private FinderRun Start(params string[] arguments) => FinderRun.Executing(["a", "b", "c"], arguments, commands, terminal);

    private Task<FzfProcessResult> NoteTerminal(string command, CancellationToken cancellationToken)
    {
        before = terminal.Script.Writes;
        wasRaw = terminal.Script.IsRawMode;
        return Task.FromResult(FzfProcessResult.Exited(0));
    }

    private void AssertRestored()
    {
        Assert.IsFalse(terminal.Script.IsRawMode);
        Assert.IsFalse(terminal.Read(screen => screen.IsAlternateScreenActive));
    }
}
