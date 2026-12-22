using Snip.Fzf.Options;
using Snip.Fzf.Render.Sections;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Finder.Loop;

// The raw lists and the header and field changes are fzf 0.76.0's, measured under tmux (40x10) on 2026-12-21.
[TestClass]
public sealed class FzfFinderListTests
{
    private const string Line = "─────────────────────────────────";
    private static readonly string[] Lines = ["alpha one", "beta two", "gamma three", "delta four"];

    [TestMethod]
    public async Task RunAsync_Raw_ListsEveryItemAndCountsTheMatches()
    {
        FinderRun run = FinderRun.Of(Lines, "--raw", "--bind=ctrl-t:up-match,ctrl-r:best");
        await run.SeesAsync("4/4");

        run.Type("ta");
        await run.SeesAsync("2/4");

        CollectionAssert.AreEqual(
            new[] { "", "", "", "", "▖ delta four", "▖ gamma three", "▖ beta two", "▌ alpha one", $"  2/4 {Line}", "> ta" },
            run.Rows());
        Assert.AreNotEqual(run.Terminal.Read(screen => screen.Frame[5, 2].Style), run.Terminal.Read(screen => screen.Frame[4, 4].Style));

        run.Press(Keys.Ctrl('t'));
        await run.SeesCurrentAsync("beta two");
        run.Press(Keys.Ctrl('t'));
        await run.SeesCurrentAsync("delta four");
        run.Press(Keys.Ctrl('r'));
        await run.SeesCurrentAsync("beta two");
    }

    [TestMethod]
    public async Task RunAsync_RawWithNoMatch_AcceptsTheItemUnderTheCursor()
    {
        FinderRun run = FinderRun.Of(Lines, "--raw", "--bind=ctrl-r:best");
        await run.SeesAsync("4/4");
        run.Type("zzz");
        await run.SeesAsync("0/4", "alpha one");

        run.Press(Keys.Ctrl('r'), Keys.Enter);

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("alpha one\n", run.Output);
    }

    [TestMethod]
    public async Task RunAsync_RawSelectAll_MarksTheMatchesOnly()
    {
        FinderRun run = FinderRun.Of(Lines, "--raw", "--multi", "--bind=ctrl-t:select-all");
        await run.SeesAsync("4/4");
        run.Type("ta");
        await run.SeesAsync("2/4");
        run.Press(Keys.Ctrl('t'));
        await run.SeesAsync("2/4 (2)", "▖┃delta four", "▖┃beta two", "▖ gamma three");

        run.Press(Keys.Enter);

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("beta two\ndelta four\n", run.Output);
    }

    [TestMethod]
    public async Task ToggleRaw_AfterExclude_ListsTheExcludedItemInRawModeOnly()
    {
        FinderRun run = FinderRun.Of(Lines, "--raw", "--bind=ctrl-t:exclude,ctrl-r:toggle-raw");
        await run.SeesAsync("4/4");
        run.Press(Keys.Ctrl('t'));
        await run.SeesAsync("3/4", "alpha one");

        run.Press(Keys.Ctrl('r'));
        await run.Terminal.SeesAsync(screen => !screen.Frame.ToString().Contains("alpha one", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task Change_HeaderLines_KeepsTheCursorOnItsItem()
    {
        RecordingPart part = new();
        part.OnF5 = _ =>
        {
            FzfFinderSession session = part.Session;
            session.Candidates.Change(session.Candidates.Settings with { HeaderLines = 1 });
            session.Display.Look = session.Display.Look with { Layout = session.Display.Look.Layout with { HeaderLines = 1 } };
            session.Rounds.CursorItemIndex = 2;
            session.Search.SearchAgain();
            return ValueTask.CompletedTask;
        };
        FinderRun run = FinderRun.With([part], Lines, []);
        await run.SeesAsync("4/4");
        run.Press(Keys.Up, Keys.Up);
        await run.SeesCurrentAsync("gamma three");

        run.Press(Keys.F5);
        await run.SeesAsync("3/3");

        await run.SeesCurrentAsync("gamma three");
        Assert.AreEqual("  alpha one", run.Rows()[7]);
    }

    [TestMethod]
    public async Task Change_ToACursorItemThatIsGone_KeepsTheRow()
    {
        RecordingPart part = new();
        part.OnF5 = _ =>
        {
            part.Session.Rounds.CursorItemIndex = 9;
            part.Session.Search.SearchAgain();
            part.Session.Search.Nth = [new FzfFieldRange(1, 1)];
            return ValueTask.CompletedTask;
        };
        FinderRun run = FinderRun.With([part], Lines, []);
        await run.SeesAsync("4/4");
        run.Type("o");
        await run.SeesAsync("3/4");

        run.Press(Keys.F5);

        await run.SeesAsync("0/4");
    }

    [TestMethod]
    public async Task DropsUnmatchedMarks_WithOtherFields_DropsMarksOnItemsNoLongerMatched()
    {
        RecordingPart part = new();
        part.OnF5 = _ =>
        {
            part.Session.Rounds.DropsUnmatchedMarks = true;
            part.Session.Search.Nth = [new FzfFieldRange(2, 2)];
            part.Session.Search.SearchAgain();
            return ValueTask.CompletedTask;
        };
        FinderRun run = FinderRun.With([part], Lines, ["--multi", "--bind=ctrl-t:select-all"]);
        await run.SeesAsync("4/4");
        run.Type("e");
        run.Press(Keys.Ctrl('t'));
        await run.SeesAsync("4/4 (4)");

        run.Press(Keys.F5);

        await run.SeesAsync("2/4 (2)", "┃alpha one", "┃gamma three");
        Assert.IsFalse(part.Session.Rounds.DropsUnmatchedMarks);
    }

    [TestMethod]
    public async Task HandleAsync_TheMouseInJumpMode_EndsIt()
    {
        FinderRun run = FinderRun.Of(Lines, "--bind=ctrl-t:jump,jump-cancel:change-query(left)");
        await run.SeesAsync("4/4");
        run.Press(Keys.Ctrl('t'));
        await run.SeesAsync("a alpha one");

        run.Terminal.Script.Enqueue(new FzfMouseEvent(0, 0, FzfMouseButton.Left, true, false, FzfKeyModifiers.None));

        await run.SeesAsync("> left");
    }

    [TestMethod]
    public async Task HandleAsync_EventsNoPartHandles_DoNothing()
    {
        FinderRun run = FinderRun.Of(Lines);
        await run.SeesAsync("4/4");
        run.Terminal.Script.Enqueue(new FzfMouseEvent(4, 0, FzfMouseButton.Left, true, false, FzfKeyModifiers.None), new FzfCursorPositionEvent(0, 0));

        run.Press(Keys.Enter);

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("alpha one\n", run.Output);
    }

    [TestMethod]
    public async Task DescribeInfo_SetByAPart_ChangesTheCounter()
    {
        RecordingPart part = new();
        part.OnF5 = _ =>
        {
            part.Session.Display.DescribeInfo = (info, _) => ValueTask.FromResult(info with { CommandOutput = $"[{info.CounterText}]" });
            return ValueTask.CompletedTask;
        };
        FinderRun run = FinderRun.With([part], Lines, []);
        await run.SeesAsync("4/4");

        run.Press(Keys.F5);

        await run.SeesAsync("[4/4]");
    }
}
