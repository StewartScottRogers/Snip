using System.Text;
using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Screen;

namespace Snip.Fzf.Finder.Loop;

[TestClass]
public sealed class FzfFinderTests
{
    private static readonly string[] Files = ["src/main.rs", "src/lib.rs", "README.md", "src/map.rs"];

    [TestMethod]
    public async Task RunAsync_TypingAQuery_ShowsTheFilteredList()
    {
        FinderRun run = FinderRun.Of(Files);
        await run.SeesAsync("4/4", "src/lib.rs");

        run.Type("ma");
        await run.SeesAsync("2/4", "> ma");

        CollectionAssert.AreEqual(
            new[] { "", "", "", "", "", "", "▌ src/main.rs", "▌ src/map.rs", "  2/4 " + new string('─', 33), "> ma" },
            run.Rows());
    }

    [TestMethod]
    public async Task RunAsync_TheMeasuredScenario_DrawsTheFrameFzfDraws()
    {
        AnsiScreen fzf = new(new TerminalSize(40, 10));
        fzf.Write(FzfFinderCapture.QueryThenUp);
        FinderRun run = FinderRun.Of(Files);
        await run.SeesAsync("4/4");
        run.Type("m");
        await run.SeesAsync("3/4");
        run.Type("a");
        await run.SeesAsync("2/4");
        run.Press(Keys.Up);

        await run.SeesCurrentAsync("src/main.rs");

        ScreenFrame drawn = run.Terminal.Read(screen => screen.AlternateFrame);
        for (int row = 0; row < drawn.Size.Rows; row++)
        {
            for (int column = 0; column < drawn.Size.Columns; column++)
            {
                Assert.AreEqual(fzf.AlternateFrame[row, column], drawn[row, column], $"row {row} column {column}\nfzf:\n{fzf.AlternateFrame}\nsnip:\n{drawn}");
            }
        }

        Assert.AreEqual((fzf.CursorRow, fzf.CursorColumn), run.Terminal.Read(screen => (screen.CursorRow, screen.CursorColumn)));
    }

    [TestMethod]
    public async Task RunAsync_UpThenEnter_PrintsTheSecondMatch()
    {
        FinderRun run = FinderRun.Of(Files);
        await run.SeesAsync("4/4");
        run.Type("ma");
        await run.SeesAsync("2/4");
        run.Press(Keys.Up);
        await run.SeesCurrentAsync("src/main.rs");

        run.Press(Keys.Enter);

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("src/main.rs\n", run.Output);
        Assert.IsFalse(run.Terminal.Read(screen => screen.IsAlternateScreenActive));
        Assert.IsFalse(run.Terminal.Script.IsRawMode);
    }

    [TestMethod]
    public async Task RunAsync_Escape_ExitsWith130AndPrintsNothing()
    {
        FinderRun run = FinderRun.Of(Files, "--print-query");
        await run.SeesAsync("4/4");

        run.Press(Keys.Escape);

        Assert.AreEqual(130, await run.EndsAsync());
        Assert.AreEqual(string.Empty, run.Output);
    }

    [TestMethod]
    [DataRow('c')]
    [DataRow('g')]
    [DataRow('q')]
    public async Task RunAsync_AbortKeys_ExitWith130(char key)
    {
        FinderRun run = FinderRun.Of(Files);
        await run.SeesAsync("4/4");

        run.Press(Keys.Ctrl(key));

        Assert.AreEqual(130, await run.EndsAsync());
        Assert.AreEqual(string.Empty, run.Output);
    }

    [TestMethod]
    public async Task RunAsync_EnterWithNoMatch_ExitsWith1()
    {
        FinderRun run = FinderRun.Of(Files, "--query=zzz");
        await run.SeesAsync("0/4", "> zzz");

        run.Press(Keys.Enter);

        Assert.AreEqual(1, await run.EndsAsync());
        Assert.AreEqual(string.Empty, run.Output);
    }

    [TestMethod]
    public async Task RunAsync_MarkedItems_PrintsThemInMarkingOrder()
    {
        FinderRun run = FinderRun.Of(Files, "--multi", "--bind=multi:put(x)+backward-delete-char");
        await run.SeesAsync("4/4 (0)");
        run.Press(Keys.Up, Keys.Tab);
        await run.SeesAsync("4/4 (1)");
        run.Press(Keys.Tab);
        await run.SeesAsync("4/4 (2)");

        run.Press(Keys.Enter);

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("src/lib.rs\nsrc/main.rs\n", run.Output);
    }

    [TestMethod]
    public async Task RunAsync_AResize_RedrawsOnTheNewSize()
    {
        FinderRun run = FinderRun.Of(Files, "--disabled", "--bind=resize:put(r)");
        await run.SeesAsync("4/4");

        run.Terminal.Resize(new TerminalSize(20, 5));

        await run.SeesAsync("> r");
        Assert.AreEqual(string.Join("\n", new[] { "▌ README.md", "▌ src/lib.rs       │", "▌ src/main.rs      │", "  4/4 " + new string('─', 13), "> r" }), string.Join("\n", run.Rows()));
    }

    [TestMethod]
    public async Task RunAsync_InputAfterTheStart_UpdatesTheList()
    {
        ScriptedCandidates candidates = new ScriptedCandidates().Send("one");
        FinderRun run = FinderRun.Reading(candidates);
        await run.Clock.ElapseAsync(TimeSpan.FromMilliseconds(20));
        await run.SeesAsync("1/1", "one");

        candidates.Send("two");
        await run.SeesAsync("2/2", "two");
        candidates.Send("three").End();

        await run.SeesAsync("3/3", "three");
        run.Press(Keys.Escape);
        Assert.AreEqual(130, await run.EndsAsync());
    }

    [TestMethod]
    public async Task RunAsync_WhileReading_TurnsTheSpinner()
    {
        FinderRun run = FinderRun.Reading(new ScriptedCandidates().Send("one"), "--tac");
        await run.Clock.ElapseAsync(TimeSpan.FromMilliseconds(100));
        await run.SeesAsync("1/1");
        string first = run.Rows()[^2];

        await run.Clock.ElapseAsync(TimeSpan.FromMilliseconds(100));

        await run.Terminal.SeesAsync(screen => screen.Frame.RowText(8).TrimEnd() != first);
        run.Interrupt();
        Assert.AreEqual(130, await run.EndsAsync());
        Assert.IsTrue(run.Candidates.Stopped.IsCancellationRequested);
    }

    [TestMethod]
    public async Task RunAsync_Interrupted_RestoresTheTerminalAndExitsWith130()
    {
        FinderRun run = FinderRun.Of(Files);
        await run.SeesAsync("4/4");

        run.Interrupt();

        Assert.AreEqual(130, await run.EndsAsync());
        Assert.AreEqual(string.Empty, run.Output);
        Assert.IsFalse(run.Terminal.Script.IsRawMode);
    }

    [TestMethod]
    public async Task RunAsync_ATerminalThatFails_RestoresItAndThrows()
    {
        ObservedTerminal terminal = FinderRun.ScreenOf(40, 10);
        terminal.ReadFailure = new IOException("gone");
        FinderRun run = FinderRun.With([], Files, [], terminal);

        await Assert.ThrowsExactlyAsync<IOException>(run.EndsAsync);

        Assert.IsFalse(terminal.Script.IsRawMode);
    }

    [TestMethod]
    public async Task RunAsync_ASourceThatFails_Throws()
    {
        FinderRun run = FinderRun.Reading(new ScriptedCandidates { Failure = new InvalidOperationException("broken") }.End());

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(run.EndsAsync);
    }

    [TestMethod]
    public async Task RunAsync_NoRequest_Throws() =>
        await Assert.ThrowsExactlyAsync<ArgumentNullException>(() => FzfFinder.RunAsync(null!, CancellationToken.None));

    [TestMethod]
    public async Task RunAsync_Select1WithOneMatch_PrintsItWithoutTheTerminal()
    {
        FinderRun run = FinderRun.Of(Files, "--select-1", "--query=main", "--print-query", "--expect=ctrl-t");

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("main\n\nsrc/main.rs\n", run.Output);
        Assert.IsEmpty(run.Terminal.Script.Writes);
    }

    [TestMethod]
    public async Task RunAsync_Select1WithMoreMatches_ShowsTheFinder()
    {
        FinderRun run = FinderRun.Of(Files, "--select-1", "--query=ma");

        await run.SeesAsync("2/4", "> ma");

        run.Press(Keys.Enter);
        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("src/map.rs\n", run.Output);
    }

    [TestMethod]
    public async Task RunAsync_Exit0WithNoMatch_ExitsWith1WithoutTheTerminal()
    {
        FinderRun run = FinderRun.Of(Files, "--exit-0", "--query=zz", "--print-query", "--expect=f1");

        Assert.AreEqual(1, await run.EndsAsync());
        Assert.AreEqual("zz\n\n", run.Output);
        Assert.IsEmpty(run.Terminal.Script.Writes);
    }

    [TestMethod]
    public async Task RunAsync_Exit0WithoutQueryAndCandidates_PrintsNothing()
    {
        FinderRun run = FinderRun.Of([], "--exit-0");

        Assert.AreEqual(1, await run.EndsAsync());
        Assert.AreEqual(string.Empty, run.Output);
    }

    [TestMethod]
    public async Task RunAsync_ExpectedKey_PrintsTheQueryTheKeyAndTheItem()
    {
        FinderRun run = FinderRun.Of(Files, "--print-query", "--expect=ctrl-t,f1", "--query=lib");
        await run.SeesAsync("1/4");

        run.Press(Keys.Ctrl('t'));

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("lib\nctrl-t\nsrc/lib.rs\n", run.Output);
    }

    [TestMethod]
    public async Task RunAsync_EnterUnderExpect_PrintsAnEmptyKeyLine()
    {
        FinderRun run = FinderRun.Of(Files, "--expect=ctrl-t", "--print0", "--multi", "--bind=start:print(queued)+select-all");
        await run.SeesAsync("4/4");
        run.Press(Keys.Up);
        await run.SeesCurrentAsync("src/lib.rs");

        run.Press(Keys.Enter);

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("\0queued\0src/lib.rs\0", run.Output);
    }

    [TestMethod]
    public async Task RunAsync_PrintQueryAction_PrintsTheQueryAlone()
    {
        FinderRun run = FinderRun.Of(Files, "--expect=ctrl-t", "--bind=enter:print(x)+print-query", "--query=\tq");
        await run.SeesAsync(">  q");

        run.Press(Keys.Enter);

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual(" q\n", run.Output);
    }

    [TestMethod]
    public async Task RunAsync_WithNthAndAcceptNth_ShowsAndPrintsTheirFields()
    {
        FinderRun run = FinderRun.Of(["1:\u001b[31mred\u001b[0m:x", "2:blue:y"], "--ansi", "--delimiter=:", "--with-nth=2", "--accept-nth=1,3");
        await run.SeesAsync("2/2", "▌ red");

        run.Press(Keys.Enter);

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("1:x\n", run.Output);
    }

    [TestMethod]
    public async Task RunAsync_HeaderLines_StayAboveTheListAndOutOfTheCount()
    {
        FinderRun run = FinderRun.Of(["NAME", "one", "two"], "--header-lines=1", "--header=top", "--footer=end");

        await run.SeesAsync("2/2", "NAME", "top", "end");

        run.Press(Keys.Enter);
        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("one\n", run.Output);
    }

    [TestMethod]
    public async Task RunAsync_NoClear_LeavesTheAlternateScreenAsItIs()
    {
        FinderRun run = FinderRun.Of(Files, "--no-clear", "--no-mouse");
        await run.SeesAsync("4/4");

        run.Press(Keys.Escape);

        Assert.AreEqual(130, await run.EndsAsync());
        Assert.IsTrue(run.Terminal.Read(screen => screen.IsAlternateScreenActive));
        Assert.DoesNotContain("?1000", Encoding.UTF8.GetString(run.Terminal.Script.WrittenBytes()));
    }

    [TestMethod]
    public async Task RunAsync_Sync_ShowsNothingUntilEverythingIsRead()
    {
        ScriptedCandidates candidates = new ScriptedCandidates().Send("one");
        FinderRun run = FinderRun.Reading(candidates, "--sync", "--bind=load:last,start:put(o)");
        Assert.IsEmpty(run.Terminal.Script.Writes);

        candidates.Send("two").End();

        await run.SeesAsync("2/2", "> o");
        await run.SeesCurrentAsync("two");
    }

    [TestMethod]
    public async Task RunAsync_ACancellationThatIsNotTheCallers_Throws()
    {
        ObservedTerminal terminal = FinderRun.ScreenOf(40, 10);
        terminal.ReadFailure = new OperationCanceledException();
        FinderRun run = FinderRun.With([], Files, [], terminal);

        await Assert.ThrowsExactlyAsync<OperationCanceledException>(run.EndsAsync);
    }
}
