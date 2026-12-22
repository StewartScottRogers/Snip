using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Terminal.Model;
using static Snip.Fzf.Finder.Settings.SettingsRun;

namespace Snip.Fzf.Finder.Settings;

// The list is on rows 7 up to 4, "alpha one" the lowest; the counter is on row 8 and the prompt on row 9.
[TestClass]
public sealed partial class FzfMousePartTests
{
    [TestMethod]
    public async Task Click_ARow_PutsTheCursorOnIt()
    {
        FinderRun run = Of();
        await run.SeesAsync("4/4");

        run.Click(5, 4);

        await run.SeesCurrentAsync("gamma three");
    }

    [TestMethod]
    public async Task Click_ARowTwice_AcceptsIt()
    {
        FinderRun run = Of();
        await run.SeesAsync("4/4");

        run.Click(6, 4);
        run.Click(6, 4);

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("beta two\n", run.Output);
    }

    [TestMethod]
    public async Task Click_TwiceUnderExpect_PrintsTheKey()
    {
        FinderRun run = Of("--expect=double-click");
        await run.SeesAsync("4/4");

        run.Click(6, 4);
        run.Click(6, 4);

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("double-click\nbeta two\n", run.Output);
    }

    [TestMethod]
    public async Task Click_UnderHeight_CountsRowsFromTheFindersFirst()
    {
        FinderRun run = OnLinesFrom(3, "--height=6");
        await run.SeesAsync("4/4");

        run.Click(5, 4);

        await run.SeesCurrentAsync("beta two");
    }

    [TestMethod]
    public async Task Click_WithoutAnAnswerWhereTheFinderIs_DoesNothing()
    {
        ObservedTerminal terminal = FinderRun.ScreenOf(40, 10);
        FinderRun run = FinderRun.With(Parts(), Lines, ["--height=6"], terminal);
        await terminal.SeesAsync(_ => terminal.Script.Writes.Count > 0);
        await run.Clock.ElapseAsync(TimeSpan.FromMilliseconds(500));
        await run.SeesAsync("4/4");
        run.Click(2, 4);

        run.Press(Keys.Enter);

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("alpha one\n", run.Output);
    }

    [TestMethod]
    public async Task Click_ThePrompt_MovesTheQueryCursor()
    {
        FinderRun run = Of("--prompt=\u001b[31mab\u001b[0m ");
        await run.SeesAsync("4/4");
        run.Type("ta");
        await run.SeesAsync("ab ta");

        run.Click(9, 4);
        run.Type("x");

        await run.SeesAsync("ab txa");
    }

    [TestMethod]
    public async Task Click_InJumpMode_EndsItOnly()
    {
        FinderRun run = Of("--bind=ctrl-t:jump");
        await run.SeesAsync("4/4");
        run.Press(Keys.Ctrl('t'));
        await run.SeesAsync("a alpha one");

        run.Terminal.Script.Enqueue(Mouse(5, 4));

        await run.SeesCurrentAsync("alpha one");
    }

    [TestMethod]
    public async Task Click_WithNoMouse_DoesNothing()
    {
        FinderRun run = Of("--no-mouse");
        await run.SeesAsync("4/4");
        run.Click(5, 4);

        run.Press(Keys.Enter);

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("alpha one\n", run.Output);
    }

    [TestMethod]
    public async Task Wheel_OverTheList_MovesTheCursor()
    {
        FinderRun run = Of();
        await run.SeesAsync("4/4");

        run.Terminal.Script.Enqueue(Mouse(5, 4, button: FzfMouseButton.ScrollUp));

        await run.SeesCurrentAsync("beta two");
    }

    [TestMethod]
    [DataRow(7, 0)]
    [DataRow(6, 0)]
    [DataRow(5, 1)]
    [DataRow(4, 0)]
    [DataRow(3, 2)]
    [DataRow(1, 3)]
    [DataRow(0, 0)]
    public async Task ItemPositionAt_WithAGap_GivesTheItemOnTheLineAndZeroOnAGapLine(int row, int position)
    {
        RecordingPart recorder = new();
        FinderRun run = FinderRun.With([.. Parts(), recorder], Lines, ["--gap"]);
        await run.SeesAsync("4/4");

        Assert.AreEqual(position, new FzfMouseScreen(recorder.Session).ItemPositionAt(7 - row) ?? -1);
    }

    [TestMethod]
    public async Task ItemPositionAt_AnEmptyLineBelowOneLineItems_IsNone()
    {
        RecordingPart recorder = new();
        FinderRun run = FinderRun.With([.. Parts(), recorder], Lines, []);
        await run.SeesAsync("4/4");

        Assert.IsNull(new FzfMouseScreen(recorder.Session).ItemPositionAt(4));
        Assert.AreEqual(1, new FzfMouseScreen(recorder.Session).AverageItemLines);
    }

    [TestMethod]
    public async Task ClickHeader_ThenChangeHeader_ForgetsTheClick()
    {
        RecordingPart recorder = new();
        FinderRun run = FinderRun.With([.. Parts(), recorder], Lines, ["--header=top", "--footer=end", "--bind=click-header:change-prompt(h ),click-footer:change-prompt(f ),ctrl-t:change-header(new)+change-footer(new)"]);
        await run.SeesAsync("4/4");
        run.Click(7, 3);
        await run.SeesAsync("h ");
        run.Click(0, 3);
        await run.SeesAsync("f ");
        Snip.Fzf.Actions.Mouse.FzfSectionClicks clicks = recorder.Session.Services.Get<Snip.Fzf.Actions.Mouse.FzfSectionClicks>();
        Assert.AreEqual((1, 2), (clicks.HeaderLine, clicks.HeaderColumn));
        Assert.AreEqual((1, 2), (clicks.FooterLine, clicks.FooterColumn));

        run.Press(Keys.Ctrl('t'));
        await run.SeesAsync("  new");

        Assert.AreEqual((0, 0), (clicks.HeaderLine, clicks.FooterLine));
    }
}
