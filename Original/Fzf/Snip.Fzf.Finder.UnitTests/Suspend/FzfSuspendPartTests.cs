using System.Text;
using Snip.Fzf.Actions.Suspend;
using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Finder.Settings;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Finder.Suspend;

/// <summary>
/// <c>ctrl-z</c> off Windows. What is written around the stop is what fzf 0.76.0 wrote in an interactive bash under
/// <c>script</c> (WSL, 2026-12-22), without the synchronized update it wraps each part in.
/// </summary>
[TestClass]
public sealed class FzfSuspendPartTests
{
    private const string MouseOff = "\u001b[?1000l\u001b[?1002l\u001b[?1006l";
    private const string MouseOn = "\u001b[?1000h\u001b[?1002h\u001b[?1006h";
    private const string PasteOff = "\u001b[?2004l\u001b[?25h";
    private const string PasteOn = "\u001b[?2004h\u001b[0m";
    private const string Clear = "\r\u001b[J";
    private const string EnterScreen = "\u001b[?1049h";
    private const string LeaveScreen = "\u001b[0m\u001b[?1049l";
    private const string FrameStart = "\u001b[?2026h\u001b[?7l\u001b[?25l";

    private readonly ObservedTerminal terminal = FinderRun.ScreenOf(40, 10);
    private readonly ScriptedJobControl jobs;

    public FzfSuspendPartTests() => jobs = new ScriptedJobControl(terminal.Script);

    [TestMethod]
    public async Task CtrlZ_FullScreen_ClearsAndLeavesTheScreenBeforeTheStopAndEntersItAfter()
    {
        FinderRun run = Start();
        await run.SeesAsync("4/4");

        run.Press(Keys.Ctrl('z'), Keys.Of('b'));
        await run.SeesAsync("> b", "1/4");

        Assert.AreEqual(1, jobs.Stops);
        Assert.IsFalse(jobs.WasRaw);
        StringAssert.EndsWith(WrittenBeforeTheStop(), Clear + MouseOff + PasteOff + LeaveScreen);
        StringAssert.StartsWith(WrittenAfterTheStop(), EnterScreen + MouseOn + PasteOn + Clear + FrameStart + "\u001b[H\u001b[0m\u001b[J");
        Assert.IsTrue(terminal.Script.IsRawMode);
    }

    [TestMethod]
    public async Task CtrlZ_WithHeight_ClearsItsLinesAndStaysOnTheMainScreen()
    {
        FinderRun run = Start("--height=5", "--no-mouse");
        await run.SeesAsync("4/4");

        run.Press(Keys.Ctrl('z'), Keys.Of('b'));
        await run.SeesAsync("> b", "1/4");

        Assert.AreEqual(1, jobs.Stops);
        Assert.IsFalse(jobs.WasRaw);
        StringAssert.EndsWith(WrittenBeforeTheStop(), Clear + PasteOff);
        StringAssert.StartsWith(WrittenAfterTheStop(), PasteOn + Clear + FrameStart);
        Assert.DoesNotContain(EnterScreen, WrittenBeforeTheStop() + WrittenAfterTheStop());
    }

    // fzf raises no resize for it.
    [TestMethod]
    public async Task CtrlZ_Zoomed_StopsOnTheMainScreenAndZoomsAgain()
    {
        FinderRun run = Start("--height=5", "--no-mouse", "--bind=ctrl-t:toggle-zoom,resize:put(r)");
        await run.SeesAsync("4/4");
        run.Press(Keys.Ctrl('t'));
        await run.Terminal.SeesAsync(screen => screen.IsAlternateScreenActive && screen.Frame.RowText(9).TrimEnd() == "> r");

        run.Press(Keys.Ctrl('z'), Keys.Of('x'));
        await run.Terminal.SeesAsync(screen => screen.IsAlternateScreenActive && screen.Frame.RowText(9).TrimEnd() == "> rx");

        StringAssert.EndsWith(WrittenBeforeTheStop(), LeaveScreen + Clear + PasteOff);
        StringAssert.StartsWith(WrittenAfterTheStop(), PasteOn + Clear + EnterScreen + FrameStart + "\u001b[H\u001b[0m\u001b[J");
    }

    [TestMethod]
    public async Task CtrlZ_KeepsTheQueryTheCursorAndTheMarks()
    {
        FinderRun run = Start("--multi");
        await run.SeesAsync("4/4");
        run.Type("a");
        run.Press(Keys.Tab, Keys.Up);
        await run.SeesAsync("▌┃alpha one", "4/4 (1)", "> a");
        await run.SeesCurrentAsync("beta two");

        run.Press(Keys.Ctrl('z'));
        await DrawsAfterAsync(() => jobs.WritesAtStop);

        await run.SeesAsync("▌┃alpha one", "4/4 (1)", "> a");
        await run.SeesCurrentAsync("beta two");
        Assert.AreEqual(1, jobs.Stops);
        run.Press(Keys.Enter);
        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("alpha one\n", run.Output);
        Assert.IsFalse(jobs.IsWatched);
    }

    [TestMethod]
    [DataRow("--no-height", EnterScreen + MouseOn + PasteOn)]
    [DataRow("--height=5", PasteOn)]
    public async Task Continued_AfterAStopThatCameLate_TakesTheTerminalAgainAndDraws(string option, string taken)
    {
        // The signal stops the process only once the finder has the terminal back; the shell then puts it in its own mode.
        jobs.ContinuesAtOnce = false;
        FinderRun run = Start(option, option == "--height=5" ? "--no-mouse" : "--multi");
        await run.SeesAsync("4/4");
        run.Press(Keys.Ctrl('z'));
        await DrawsAfterAsync(() => jobs.WritesAtStop);
        int writes = terminal.Script.Writes.Count;

        jobs.Continue();
        await DrawsAfterAsync(() => writes);

        Assert.AreEqual(1, jobs.Stops);
        StringAssert.Contains(TextOf(terminal.Script.Writes.Skip(writes)), taken + Clear + FrameStart);
        Assert.IsTrue(terminal.Script.IsRawMode);
    }

    [TestMethod]
    public async Task Continued_BeforeTheFinderTookTheTerminalBack_TakesItOnce()
    {
        FinderRun run = Start();
        await run.SeesAsync("4/4");

        run.Press(Keys.Ctrl('z'), Keys.Of('b'), Keys.Enter);

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.HasCount(2, WrittenAfterTheStop().Split(EnterScreen));
    }

    [TestMethod]
    public async Task AFinderThatNeverShows_WatchesNothing()
    {
        FinderRun run = Start("--select-1", "--query=beta");

        Assert.AreEqual(0, await run.EndsAsync());

        Assert.AreEqual("beta two\n", run.Output);
        Assert.IsFalse(jobs.IsWatched);
    }

    [TestMethod]
    public async Task ThePartIsOneOfTheFindersOwn()
    {
        FzfSuspendPart part = FzfFinderPartAttribute.CreateParts(typeof(FzfSuspendPart).Assembly).OfType<FzfSuspendPart>().Single();
        RecordingPart recorder = new();
        FinderRun run = FinderRun.With([part, recorder], ["a"], []);
        await run.SeesAsync("1/1");

        Assert.AreSame(part, recorder.Session.Services.Get<IFzfSuspension>());

        run.Interrupt();
        Assert.AreEqual(130, await run.EndsAsync());
    }

    private static string TextOf(IEnumerable<ScriptedWrite> writes) => string.Concat(writes.Select(write => Encoding.UTF8.GetString(write.Bytes)));

    /// <summary>Waits until the list is drawn whole by the writes after the first <paramref name="writes"/>; 0 is no stop yet.</summary>
    private Task DrawsAfterAsync(Func<int> writes) => terminal.SeesAsync(_ =>
        writes() > 0 && TextOf(terminal.Script.Writes.Skip(writes())).Contains(" one", StringComparison.Ordinal));

    private string WrittenBeforeTheStop() => TextOf(terminal.Script.Writes.Take(jobs.WritesAtStop));

    private string WrittenAfterTheStop() => TextOf(terminal.Script.Writes.Skip(jobs.WritesAtStop));

    private FinderRun Start(params string[] arguments)
    {
        if (arguments is ["--height=5", ..])
        {
            terminal.Script.Enqueue(new FzfCursorPositionEvent(2, 0), new FzfCursorPositionEvent(2, 0));
        }

        return FinderRun.With([new FzfSuspendPart(jobs), new FzfScreenPart()], SettingsRun.Lines, arguments, terminal);
    }
}
