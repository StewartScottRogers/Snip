using System.Text;
using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Terminal.Model;
using static Snip.Fzf.Finder.Settings.SettingsRun;

namespace Snip.Fzf.Finder.Settings;

/// <content>
/// Where a <c>--height=6</c> finder's first row is once it may have moved. Its rows 3 up to 0 hold the list, "alpha one" the lowest, and
/// its cursor is on row 5, column 2, so the terminal answers with the first row plus 5. Queries measured on fzf 0.76.0 (WSL, <c>script</c>,
/// 2026-12-22).
/// </content>
public sealed partial class FzfMousePartTests
{
    private const string PositionRequest = "\u001b[G\u001b[6n\u001b[3G";
    private const string MouseOff = "\u001b[?1000l\u001b[?1002l\u001b[?1006l";

    [TestMethod]
    public async Task Click_AfterAResize_SelectsByTheNewAnswerAndAsksOnce()
    {
        FinderRun run = await ResizedAsync();

        run.Click(5, 4);
        await AsksAsync(run, 1);
        Answer(run, topRow: 3);
        await run.SeesCurrentAsync("beta two");
        run.Click(4, 4);
        await run.SeesCurrentAsync("gamma three");

        Assert.AreEqual(1, RequestsOf(run));
    }

    [TestMethod]
    public async Task Click_WithoutAResize_DoesNotAsk()
    {
        FinderRun run = OnLinesFrom(3, "--height=6");
        await run.SeesAsync("4/4");

        run.Click(5, 4);
        await run.SeesCurrentAsync("beta two");

        Assert.AreEqual(0, RequestsOf(run));
    }

    // Typed first and handled first, up would move to "beta two" and the click would leave the cursor there.
    [TestMethod]
    public async Task Click_WithKeysTypedBeforeTheAnswer_HandlesThemAfterIt()
    {
        FinderRun run = await ResizedAsync();
        run.Terminal.Script.Enqueue(Mouse(5, 4));
        await AsksAsync(run, 1);

        // Shift-F3 is spelled like an answer from the second column.
        run.Press(Keys.Up);
        run.Terminal.Script.Enqueue(new FzfCursorPositionEvent(0, 1));
        Answer(run, topRow: 3);

        await run.SeesCurrentAsync("gamma three");
        Assert.AreEqual(1, RequestsOf(run));
    }

    [TestMethod]
    public async Task Click_WithNoAnswerAfterAResize_TurnsTheMouseOff()
    {
        FinderRun run = await ResizedAsync();
        run.Click(5, 4);
        await AsksAsync(run, 1);

        await run.Clock.ElapseAsync(TimeSpan.FromMilliseconds(500));
        await run.Terminal.SeesAsync(_ => WritesOf(run).Contains(MouseOff));
        run.Click(5, 4);
        run.Press(Keys.Enter);

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("alpha one\n", run.Output);
        Assert.AreEqual(1, RequestsOf(run));
    }

    [TestMethod]
    public async Task Click_WhileTheFinderStartsAboveTheScreen_IsIgnoredAndTheNextAsksAgain()
    {
        FinderRun run = await ResizedAsync();
        run.Terminal.Script.Enqueue(Mouse(1, 4));
        await AsksAsync(run, 1);
        Answer(run, topRow: -1);

        run.Terminal.Script.Enqueue(Mouse(4, 4));
        await AsksAsync(run, 2);
        await run.SeesCurrentAsync("alpha one");
        Assert.IsFalse(WritesOf(run).Contains(MouseOff));
        Answer(run, topRow: 3);

        await run.SeesCurrentAsync("gamma three");
    }

    [TestMethod]
    public async Task Click_WhenTheTerminalOnlySaidWhereItsCursorWas_AsksForTheFirstRow()
    {
        ObservedTerminal terminal = FinderRun.ScreenOf(40, 10);
        terminal.Script.Enqueue(new FzfCursorPositionEvent(3, 0), new FzfCursorPositionEvent(3, 0));
        FinderRun run = FinderRun.With(Parts(), Lines, ["--height=6"], terminal);
        await terminal.SeesAsync(_ => terminal.Script.Writes.Count > 1);
        await run.Clock.ElapseAsync(TimeSpan.FromMilliseconds(500));
        await run.SeesAsync("4/4");

        run.Click(5, 4);
        await AsksAsync(run, 1);
        Answer(run, topRow: 3);

        await run.SeesCurrentAsync("beta two");
    }

    [TestMethod]
    public async Task Click_InterruptedWhileTheTerminalIsAsked_EndsTheFinder()
    {
        FinderRun run = await ResizedAsync();
        run.Click(5, 4);
        await AsksAsync(run, 1);

        run.Interrupt();

        Assert.AreEqual(130, await run.EndsAsync());
        Assert.IsFalse(run.Terminal.Script.IsRawMode);
    }

    // A command with a screen of its own is followed by a full redraw; one that only leaves raw mode moves nothing.
    [TestMethod]
    [DataRow(true, 1)]
    [DataRow(false, 0)]
    public async Task Click_AfterTheTerminalWasLent_AsksOnlyWhenTheCommandHadItsOwnScreen(bool leavesScreen, int requests)
    {
        RecordingPart part = new();
        part.OnF5 = token => leavesScreen
            ? part.Session.LendTerminalAsync(_ => ValueTask.CompletedTask, token)
            : part.Session.LendTerminalKeepingScreenAsync(_ => ValueTask.CompletedTask, token);
        ObservedTerminal terminal = FinderRun.ScreenOf(40, 10);
        terminal.Script.Enqueue(Enumerable.Repeat(new FzfCursorPositionEvent(3, 0), 3));
        FinderRun run = FinderRun.With([.. Parts(), part], Lines, ["--height=6"], terminal);
        await run.SeesAsync("4/4");
        run.Press(Keys.F5);

        run.Click(5, 4);
        if (requests > 0)
        {
            await AsksAsync(run, requests);
            Answer(run, topRow: 3);
        }

        await run.SeesCurrentAsync("beta two");
        Assert.AreEqual(requests, RequestsOf(run));
    }

    [TestMethod]
    public async Task Click_WhileZoomed_DoesNotAskUntilTheFinderIsBackOnItsLines()
    {
        FinderRun run = OnLinesFrom(3, "--height=6", "--bind=ctrl-t:toggle-zoom");
        await run.SeesAsync("4/4");
        run.Press(Keys.Ctrl('t'));
        await run.Terminal.SeesAsync(screen => screen.IsAlternateScreenActive && screen.Frame.RowText(8).Contains("4/4", StringComparison.Ordinal));
        run.Click(6, 4);
        await run.SeesCurrentAsync("beta two");
        Assert.AreEqual(0, RequestsOf(run));

        run.Press(Keys.Ctrl('t'));
        run.Click(4, 4);
        await AsksAsync(run, 1);
        Answer(run, topRow: 3);

        await run.SeesCurrentAsync("gamma three");
    }

    // The finder has drawn itself again after the resize, on lines the terminal has not told of yet.
    private static async Task<FinderRun> ResizedAsync()
    {
        FinderRun run = OnLinesFrom(0, "--height=6");
        await run.SeesAsync("4/4", "delta four");
        run.Terminal.Resize(new TerminalSize(40, 12));
        await run.SeesAsync("4/4", "delta four");
        return run;
    }

    private static void Answer(FinderRun run, int topRow) => run.Terminal.Script.Enqueue(new FzfCursorPositionEvent(topRow + 5, 0));

    private static Task AsksAsync(FinderRun run, int times) => run.Terminal.SeesAsync(_ => RequestsOf(run) == times);

    private static int RequestsOf(FinderRun run) => WritesOf(run).Count(PositionRequest.Equals);

    private static List<string> WritesOf(FinderRun run) => [.. run.Terminal.Script.Writes.Select(write => Encoding.UTF8.GetString(write.Bytes))];
}
