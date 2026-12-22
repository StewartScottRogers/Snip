using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Finder.Loop;

[TestClass]
public sealed class FzfFinderEventTests
{
    private static readonly string[] Files = ["src/main.rs", "src/lib.rs", "README.md", "src/map.rs"];

    [TestMethod]
    public async Task RunAsync_BoundEvents_RunInFzfsOrder()
    {
        FinderRun run = FinderRun.Of(["only"], "--bind=start:print(start),load:print(load),one:print(one),result:print(result),result-final:print(final)");
        await run.SeesAsync("1/1");

        run.Press(Keys.Enter);

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("start\nload\none\nresult\nfinal\nonly\n", run.Output);
    }

    [TestMethod]
    public async Task RunAsync_NothingMatches_RaisesZero()
    {
        FinderRun run = FinderRun.Of(Files, "--bind=zero:abort", "--query=zzz");

        Assert.AreEqual(130, await run.EndsAsync());
    }

    [TestMethod]
    public async Task RunAsync_ResultsWhileReading_RaiseResultButNotTheFinalOne()
    {
        ScriptedCandidates candidates = new ScriptedCandidates().Send("one");
        FinderRun run = FinderRun.Reading(candidates, "--bind=result:print(result),result-final:print(final),load:print(load)");
        await run.Clock.ElapseAsync(TimeSpan.FromMilliseconds(20));
        await run.SeesAsync("1/1");

        candidates.Send("two").End();
        await run.SeesAsync("  2/2");
        run.Press(Keys.Enter);

        Assert.AreEqual(0, await run.EndsAsync());
        StringAssert.StartsWith(run.Output, "result\n");
        StringAssert.EndsWith(run.Output, "load\nresult\nfinal\none\n");
    }

    [TestMethod]
    public async Task RunAsync_FocusBinding_FollowsTheCursorOnce()
    {
        FinderRun run = FinderRun.Of(Files, "--disabled", "--bind=focus:put(f)");
        await run.SeesAsync("> f");

        run.Press(Keys.Up);

        await run.SeesAsync("> ff");
        run.Press(Keys.Of('x'), Keys.Enter);
        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("src/lib.rs\n", run.Output);
    }

    [TestMethod]
    public async Task RunAsync_FocusBindingOnAnEmptyList_RunsOnceTheItemIsGone()
    {
        FinderRun run = FinderRun.Of(["one"], "--bind=focus:change-query(zzz)");

        await run.SeesAsync("0/1", "> zzz");
    }

    [TestMethod]
    public async Task RunAsync_ATimerBinding_RunsAtEachInterval()
    {
        FinderRun run = FinderRun.Of(Files, "--disabled", "--bind=every(2):put(t)");
        await run.SeesAsync("4/4");

        await run.Clock.ElapseAsync(TimeSpan.FromSeconds(2));
        await run.SeesAsync("> t");
        await run.Clock.ElapseAsync(TimeSpan.FromSeconds(2));

        await run.SeesAsync("> tt");
        run.Press(Keys.Escape);
        Assert.AreEqual(130, await run.EndsAsync());
    }

    [TestMethod]
    public async Task RunAsync_ATimerInJumpMode_CancelsTheJump()
    {
        FinderRun run = FinderRun.Of(Files, "--disabled", "--bind=every(2):put(t),ctrl-o:jump,jump-cancel:put(c)");
        await run.SeesAsync("4/4");
        run.Press(Keys.Ctrl('o'));
        await run.Terminal.SeesAsync(screen => screen.Frame.RowText(7).StartsWith('a'));

        await run.Clock.ElapseAsync(TimeSpan.FromSeconds(2));

        await run.SeesAsync("> c");
        await run.SeesCurrentAsync("src/main.rs");
    }

    [TestMethod]
    public async Task RunAsync_AJumpLabel_MovesTheCursorAndRaisesJump()
    {
        FinderRun run = FinderRun.Of(Files, "--disabled", "--bind=ctrl-o:jump,jump:put(j)");
        await run.SeesAsync("4/4");

        run.Press(Keys.Ctrl('o'), Keys.Of('d'));

        await run.SeesAsync("> j");
        await run.SeesCurrentAsync("README.md");
    }

    [TestMethod]
    public async Task RunAsync_AJumpAcceptLabel_PrintsItsItem()
    {
        FinderRun run = FinderRun.Of(Files, "--jump-labels=xyz", "--bind=ctrl-o:jump-accept");
        await run.SeesAsync("4/4");

        run.Press(Keys.Ctrl('o'), Keys.Of('y'));

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("src/lib.rs\n", run.Output);
    }

    [TestMethod]
    public async Task RunAsync_AKeyThatIsNoLabel_CancelsTheJump()
    {
        FinderRun run = FinderRun.Of(Files, "--disabled", "--bind=ctrl-o:jump,jump-cancel:put(c)");
        await run.SeesAsync("4/4");

        run.Press(Keys.Ctrl('o'), Keys.Up);

        await run.SeesAsync("> c");
        await run.SeesCurrentAsync("src/main.rs");
    }

    [TestMethod]
    public async Task RunAsync_AnExpectedKeyInJumpMode_Accepts()
    {
        FinderRun run = FinderRun.Of(Files, "--expect=ctrl-t", "--bind=ctrl-o:jump");
        await run.SeesAsync("4/4");

        run.Press(Keys.Ctrl('o'), Keys.Ctrl('t'));

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("ctrl-t\nsrc/main.rs\n", run.Output);
    }

    [TestMethod]
    public async Task RunAsync_AnotherEventInJumpMode_CancelsTheJumpFirst()
    {
        FinderRun run = FinderRun.Of(Files, "--disabled", "--bind=ctrl-o:jump,jump-cancel:put(c),resize:put(r)");
        await run.SeesAsync("4/4");
        run.Press(Keys.Ctrl('o'));

        run.Terminal.Resize(new TerminalSize(40, 10));

        await run.SeesAsync("> cr");
    }

    [TestMethod]
    public async Task RunAsync_APaste_TypesItAsOneChange()
    {
        FinderRun run = FinderRun.Of(Files, "--disabled", "--bind=change:put(!)");
        await run.SeesAsync("4/4");

        run.Terminal.Script.Enqueue(new FzfPasteEvent("abé\u007fc"));

        await run.SeesAsync("> abc!");
    }

    [TestMethod]
    public async Task RunAsync_APastedLineEnd_Accepts()
    {
        FinderRun run = FinderRun.Of(Files, "--print-query");
        await run.SeesAsync("4/4");

        run.Terminal.Script.Enqueue(new FzfPasteEvent("li\rb"));

        Assert.AreEqual(0, await run.EndsAsync());
        StringAssert.StartsWith(run.Output, "li\n");
    }

    [TestMethod]
    public async Task RunAsync_AMouseEventWithNoPart_IsLeft()
    {
        FinderRun run = FinderRun.Of(Files);
        await run.SeesAsync("4/4");

        run.Terminal.Script.Enqueue(new FzfMouseEvent(1, 1, FzfMouseButton.Left, true, false, FzfKeyModifiers.None));
        run.Press(Keys.Enter);

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("src/main.rs\n", run.Output);
    }

    // --tac lists the last item first, but fzf starts tracking from the first one read (Merger.First).
    [TestMethod]
    public async Task RunAsync_Track_KeepsTheCursorOnItsItemAsMoreArrive()
    {
        ScriptedCandidates candidates = new ScriptedCandidates().Send("one", "two");
        FinderRun run = FinderRun.Reading(candidates, "--tac", "--track");
        await run.Clock.ElapseAsync(TimeSpan.FromMilliseconds(100));
        await run.SeesAsync("2/2", "+T");
        await run.SeesCurrentAsync("one");

        candidates.Send("three").End();

        await run.SeesAsync("3/3", "three");
        await run.SeesCurrentAsync("one");
    }

    // Measured with fzf 0.76.0 on 2026-12-21 (10 rows by 40 columns, seq -f item%g 20 and last, Ctrl-L, Ctrl-X, Enter): item19.
    [TestMethod]
    public async Task RunAsync_TrackWhenTheListShrinksBelowTheCursor_KeepsTheCursorsRow()
    {
        string[] lines = [.. Enumerable.Range(1, 20).Select(number => $"item{number}"), "last"];
        FinderRun run = FinderRun.Of(lines, "--track", "--no-sort", "--bind=ctrl-l:last,ctrl-x:change-query(item1)");
        await run.SeesAsync("21/21");
        run.Press(Keys.Ctrl('l'));
        await run.SeesCurrentAsync("last");

        run.Press(Keys.Ctrl('x'));

        await run.SeesAsync("11/21");
        await run.SeesCurrentAsync("item19");
    }

    [TestMethod]
    public async Task RunAsync_TrackCurrentWhenItsItemGoes_KeepsTheRowAndStopsTracking()
    {
        FinderRun run = FinderRun.Of(Files, "--no-sort", "--bind=ctrl-t:track-current,ctrl-x:change-query(src)");
        await run.SeesAsync("4/4");
        run.Press(Keys.Up, Keys.Up, Keys.Ctrl('t'));
        await run.SeesAsync("+t");

        run.Press(Keys.Ctrl('x'));

        await run.SeesAsync("3/4");
        await run.SeesCurrentAsync("src/map.rs");
        Assert.DoesNotContain("+t", run.Rows()[^2]);
    }

    [TestMethod]
    public async Task RunAsync_TrackWhenItsItemGoesFromALongList_LeavesTheCursorWhereItIs()
    {
        FinderRun run = FinderRun.Of(Files, "--track", "--no-sort", "--bind=ctrl-x:change-query(lib)");
        await run.SeesAsync("4/4");

        run.Press(Keys.Ctrl('x'));

        await run.SeesAsync("1/4");
        await run.SeesCurrentAsync("src/lib.rs");
    }

    [TestMethod]
    public async Task RunAsync_ToggleSort_ShowsTheIndicatorAndSearchesAgain()
    {
        FinderRun run = FinderRun.Of(["abc", "ab"], "--query=ab", "--bind=ctrl-s:toggle-sort");
        await run.SeesAsync("2/2 +S");
        await run.SeesCurrentAsync("ab");

        run.Press(Keys.Ctrl('s'));

        await run.SeesAsync("2/2 -S");
        await run.SeesCurrentAsync("abc");
    }

    [TestMethod]
    public async Task RunAsync_Exclude_LeavesTheItemOutAndKeepsTheMarks()
    {
        FinderRun run = FinderRun.Of(Files, "--multi", "--bind=ctrl-x:exclude");
        await run.SeesAsync("4/4 (0)");
        run.Press(Keys.Tab, Keys.Up);
        await run.SeesAsync("4/4 (1)");

        run.Press(Keys.Ctrl('x'));

        await run.Terminal.SeesAsync(screen => screen.Frame.ToString().Contains("3/4 (1)"));
    }

    [TestMethod]
    public async Task RunAsync_HideInput_DrawsNoPromptAndNoCursor()
    {
        FinderRun run = FinderRun.Of(Files, "--bind=ctrl-x:hide-input");
        await run.SeesAsync("4/4");

        run.Press(Keys.Ctrl('x'));

        await run.Terminal.SeesAsync(screen => !screen.Frame.ToString().Contains("4/4") && !screen.IsCursorVisible);
    }

    [TestMethod]
    public async Task RunAsync_WaitAfterAQueryChange_RunsTheRestOnTheNewResults()
    {
        FinderRun run = FinderRun.Of(Files, "--bind=ctrl-x:change-query(lib)+wait+accept");
        await run.SeesAsync("4/4");

        run.Press(Keys.Ctrl('x'));

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("src/lib.rs\n", run.Output);
    }

    [TestMethod]
    public async Task RunAsync_WaitWithNothingToWaitFor_RunsOn()
    {
        FinderRun run = FinderRun.Of(Files, "--bind=ctrl-x:wait+accept");
        await run.SeesAsync("4/4");

        run.Press(Keys.Ctrl('x'));

        Assert.AreEqual(0, await run.EndsAsync());
    }

    [TestMethod]
    public async Task RunAsync_ALongWait_ShowsItAndDropsWhatIsTyped()
    {
        ScriptedCandidates candidates = new ScriptedCandidates().Send("one");
        FinderRun run = FinderRun.Reading(candidates, "--disabled", "--bind=start:wait+put(w)");
        await run.Clock.ElapseAsync(TimeSpan.FromMilliseconds(20));
        await run.SeesAsync("1/1", "one");
        await run.Clock.ElapseAsync(TimeSpan.FromMilliseconds(200));
        await run.Terminal.SeesAsync(screen => screen.Frame.ToString().Contains("1/1 (..)") && !screen.IsCursorVisible);

        run.Terminal.Script.Enqueue(
            new FzfPasteEvent("p"), new FzfMouseEvent(1, 1, FzfMouseButton.Left, true, false, FzfKeyModifiers.None), Keys.Of('x'));
        await run.Terminal.WhenReadAsync(3);
        candidates.End();

        await run.Terminal.SeesAsync(screen => screen.Frame.RowText(9).TrimEnd() == "> w" && screen.IsCursorVisible);
    }

    [TestMethod]
    public async Task RunAsync_TrackCurrentThenAnotherItem_StopsTracking()
    {
        FinderRun run = FinderRun.Of(Files, "--bind=ctrl-t:track-current");
        await run.SeesAsync("4/4");
        run.Press(Keys.Ctrl('t'));
        await run.SeesAsync("+t");

        run.Press(Keys.Up);

        await run.Terminal.SeesAsync(screen => !screen.Frame.ToString().Contains("+t"));
    }

    [TestMethod]
    public async Task RunAsync_TrackWhenNothingMatches_ShowsAnEmptyList()
    {
        RecordingPart part = new();
        FinderRun run = FinderRun.With([part], Files, ["--track"]);
        await run.SeesAsync("4/4");

        run.Type("z");

        await run.SeesAsync("0/4 +T");
        Assert.IsNull(part.Session.Query.CurrentItemText);
        run.Type("z");
        await run.SeesAsync("> zz");
        run.Press(Keys.Enter);
        Assert.AreEqual(1, await run.EndsAsync());
    }

    [TestMethod]
    public async Task RunAsync_TrackCurrentWhenNothingMatches_StopsTracking()
    {
        FinderRun run = FinderRun.Of(Files, "--bind=ctrl-t:track-current");
        await run.SeesAsync("4/4");
        run.Press(Keys.Ctrl('t'));
        await run.SeesAsync("+t");

        run.Type("z");

        await run.SeesAsync("  0/4 ─");
    }

    [TestMethod]
    public async Task RunAsync_LeftInTheQuery_MovesOnlyTheCursor()
    {
        FinderRun run = FinderRun.Of(Files, "--query=ma");
        await run.Terminal.SeesAsync(screen => screen.Frame.ToString().Contains("2/4") && screen.CursorColumn == 4);

        run.Press(Keys.Left);

        await run.Terminal.SeesAsync(screen => screen.CursorColumn == 3);
        await run.SeesAsync("2/4", "> ma");
    }

    [TestMethod]
    public async Task RunAsync_ScrollOff_KeepsLinesAroundTheCursor()
    {
        RecordingPart part = new();
        FinderRun run = FinderRun.With([part], [.. Enumerable.Range(1, 20).Select(number => $"item{number}")], ["--scroll-off=2"]);
        await run.SeesAsync("20/20");

        run.Press([.. Enumerable.Repeat(Keys.Up, 6)]);

        await run.SeesAsync("item9");
        await run.SeesCurrentAsync("item7");
        Assert.AreEqual(1, part.Session.Display.Offset);
    }

    [TestMethod]
    public async Task RunAsync_Tail_KeepsTheLastCandidates()
    {
        ScriptedCandidates candidates = new ScriptedCandidates().Send("one", "two");
        FinderRun run = FinderRun.Reading(candidates, "--tail=2");
        await run.Clock.ElapseAsync(TimeSpan.FromMilliseconds(20));
        await run.SeesAsync("2/2", "one");

        candidates.Send("three").End();

        await run.SeesAsync("2/2", "two", "three");
        Assert.DoesNotContain("▌ one", run.Rows());
    }

    [TestMethod]
    public async Task RunAsync_TrackWithoutCandidates_HasNothingToTrack()
    {
        FinderRun run = FinderRun.Of([], "--track", "--bind=result-final:accept");

        Assert.AreEqual(1, await run.EndsAsync());
    }
}
