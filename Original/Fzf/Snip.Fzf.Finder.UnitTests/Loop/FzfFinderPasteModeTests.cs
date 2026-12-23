using System.Text;
using Snip.Fzf.Finder.Execution;
using Snip.Fzf.Process.Running;
using Snip.Fzf.Terminal.Inline;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Finder.Loop;

/// <summary>
/// What a full-screen finder asks the terminal at startup, and the bracketed paste mode it and a command it runs leave behind, as fzf
/// 0.76.0 does (fzf-0.76.0-linux_amd64 under <c>script</c> in a Linux container, 10 rows by 40 columns, measured on 2026-12-23 with
/// the replies <c>ESC[4;1R</c>, the report named here, <c>ESC[4;1R</c>).
/// </summary>
[TestClass]
public sealed class FzfFinderPasteModeTests
{
    private const string EnterScreen = "\u001b[?1049h";
    private const string LeaveScreen = "\u001b[0m\u001b[?1049l";
    private const string PasteModeQuery = "\u001b[?2004$p";
    private const string Queries = "\u001b[?2026h\u001b[?7l\u001b[?25l\u001b[6n" + PasteModeQuery + "\u001b[6n\u001b[0m\u001b[?25h\u001b[?7h\u001b[?2026l";
    private const string MouseOn = "\u001b[?1000h\u001b[?1002h\u001b[?1006h";
    private const string MouseOff = "\u001b[?1000l\u001b[?1002l\u001b[?1006l";
    private const string PasteOn = "\u001b[?2004h";
    private const string PasteOff = "\u001b[?2004l";
    private const string ShowCursor = "\u001b[?25h";

    private static readonly FzfCursorPositionEvent FourthRow = new(3, 0);

    private readonly ObservedTerminal terminal = FinderRun.ScreenOf(40, 10);

    [TestMethod]
    [DataRow(null, PasteOff)]
    [DataRow(0, PasteOff)]
    [DataRow(1, PasteOn)]
    [DataRow(2, PasteOff)]
    [DataRow(3, PasteOn)]
    [DataRow(4, PasteOff)]
    public async Task RunAsync_FullScreen_AsksOnceAndLeavesPasteModeAsReported(int? setting, string pasteMode)
    {
        terminal.FullScreenAnswers = AnswersWith(setting);
        FinderRun run = FinderRun.With([], ["one", "two"], [], terminal);
        await run.SeesAsync("2/2");

        run.Press(Keys.Enter);

        Assert.AreEqual(0, await run.EndsAsync());
        string written = TextOf(terminal.Script.Writes);
        StringAssert.StartsWith(written, EnterScreen + Queries + MouseOn + PasteOn);
        Assert.HasCount(2, written.Split(PasteModeQuery));
        StringAssert.EndsWith(written, LeaveScreen + MouseOff + pasteMode + ShowCursor);
        Assert.IsFalse(terminal.Script.IsRawMode);
    }

    [TestMethod]
    public async Task RunAsync_FullScreenAndATerminalThatNeverAnswers_StartsAfterHalfASecondWithTheMouse()
    {
        terminal.FullScreenAnswers = [];
        FinderRun run = FinderRun.With([], ["one", "two"], [], terminal);
        await terminal.SeesAsync(_ => terminal.Script.Writes.Count == 2);
        run.Type("tw");
        await run.Clock.ElapseAsync(FzfInlineScope.QueryTimeout);
        await run.SeesAsync("> tw", "1/2");

        run.Press(Keys.Enter);

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("two\n", run.Output);
        string written = TextOf(terminal.Script.Writes);
        StringAssert.StartsWith(written, EnterScreen + Queries + MouseOn + PasteOn);
        StringAssert.EndsWith(written, LeaveScreen + MouseOff + PasteOff + ShowCursor);
    }

    [TestMethod]
    public async Task RunAsync_FullScreenWithKeysTypedBetweenTheAnswers_HandlesThemInOrder()
    {
        terminal.FullScreenAnswers = [Keys.Of('t'), FourthRow, Keys.Of('w'), new FzfPasteModeReportEvent(1), FourthRow];
        FinderRun run = FinderRun.With([], ["one", "two"], [], terminal);
        run.Type("o");

        await run.SeesAsync("> two", "1/2");
    }

    // The terminal said nothing about paste mode yet and the finder has not turned it on, so it stays as it is.
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task RunAsync_FullScreenStoppedWhileTheTerminalIsAsked_LeavesTheScreenAndTouchesNoMode(bool fails)
    {
        terminal.FullScreenAnswers = [];
        terminal.ReadFailure = fails ? new IOException("gone") : null;
        FinderRun run = FinderRun.With([], ["one", "two"], [], terminal);
        if (fails)
        {
            await Assert.ThrowsExactlyAsync<IOException>(run.EndsAsync);
        }
        else
        {
            await terminal.SeesAsync(_ => terminal.Script.Writes.Count == 2);
            run.Interrupt();
            Assert.AreEqual(130, await run.EndsAsync());
        }

        Assert.AreEqual(EnterScreen + Queries + LeaveScreen, TextOf(terminal.Script.Writes));
        Assert.IsFalse(terminal.Script.IsRawMode);
    }

    [TestMethod]
    [DataRow("--no-height", null, PasteOff)]
    [DataRow("--no-height", 1, PasteOn)]
    [DataRow("--no-height", 2, PasteOff)]
    [DataRow("--no-height", 3, PasteOn)]
    [DataRow("--height=5", null, PasteOff)]
    [DataRow("--height=5", 1, PasteOn)]
    [DataRow("--height=5", 2, PasteOff)]
    [DataRow("--height=5", 3, PasteOn)]
    public async Task Execute_GivesTheCommandPasteModeAsReportedAndTurnsItOnAgainAfter(string height, int? setting, string pasteMode)
    {
        IReadOnlyList<ScriptedWrite> before = [];
        CommandScript commands = new()
        {
            OnRun = (_, _) =>
            {
                before = terminal.Script.Writes;
                return Task.FromResult(FzfProcessResult.Exited(0));
            },
        };
        bool isFullScreen = height == "--no-height";
        terminal.FullScreenAnswers = AnswersWith(setting);
        if (!isFullScreen)
        {
            terminal.Script.Enqueue([.. AnswersWith(setting), FourthRow]);
        }

        FinderRun run = FinderRun.Executing(["one", "two"], [height, "--bind=ctrl-t:execute(vi)"], commands, terminal);
        await run.SeesAsync("2/2");

        run.Press(Keys.Ctrl('t'), Keys.Of('w'));
        await run.SeesAsync("> w", "1/2");

        string screenForCommand = isFullScreen ? LeaveScreen : EnterScreen + "\u001b[H";
        StringAssert.EndsWith(TextOf(before), MouseOff + pasteMode + ShowCursor + screenForCommand);
        StringAssert.StartsWith(TextOf(terminal.Script.Writes.Skip(before.Count)), (isFullScreen ? EnterScreen : LeaveScreen) + MouseOn + PasteOn);
    }

    private static FzfTerminalEvent[] AnswersWith(int? setting) =>
        setting is int reported ? [FourthRow, new FzfPasteModeReportEvent(reported), FourthRow] : [FourthRow, FourthRow];

    private static string TextOf(IEnumerable<ScriptedWrite> writes) => string.Concat(writes.Select(write => Encoding.UTF8.GetString(write.Bytes)));
}
