using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Finder.Loop;

[TestClass]
public sealed class FzfFinderScreenTests
{
    private static readonly string[] Files = ["src/main.rs", "src/lib.rs", "README.md", "src/map.rs"];

    [TestMethod]
    public async Task RunAsync_Height_DrawsOnLinesOfTheMainScreenAndClearsThem()
    {
        ObservedTerminal terminal = Answering(top: 2);
        RecordingPart part = new();
        FinderRun run = FinderRun.With([part], Files, ["--height=5"], terminal);
        await run.SeesAsync("4/4", "src/lib.rs");
        Assert.IsFalse(terminal.Read(screen => screen.IsAlternateScreenActive));
        Assert.AreEqual(2, part.Session.Screen.TopRow);

        run.Press(Keys.Enter);

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("src/main.rs\n", run.Output);
        Assert.IsTrue(terminal.Read(screen => string.IsNullOrWhiteSpace(screen.PrimaryFrame.ToString())));
    }

    [TestMethod]
    public async Task RunAsync_HeightWithKeysTypedEarly_HandlesThemFirst()
    {
        ObservedTerminal terminal = FinderRun.ScreenOf(40, 10);
        terminal.Script.Enqueue(Keys.Of('l'), new FzfCursorPositionEvent(0, 0), new FzfCursorPositionEvent(0, 0), Keys.Of('i'), new FzfCursorPositionEvent(0, 0));

        FinderRun run = FinderRun.With([], Files, ["--height=50%"], terminal);

        await run.SeesAsync("1/4", "> li");
    }

    [TestMethod]
    public async Task RunAsync_HeightAndNoClear_LeavesTheLinesAsDrawn()
    {
        ObservedTerminal terminal = Answering(top: 0);
        FinderRun run = FinderRun.With([], Files, ["--height=5", "--no-clear"], terminal);
        await run.SeesAsync("4/4");

        run.Press(Keys.Escape);

        Assert.AreEqual(130, await run.EndsAsync());
        StringAssert.Contains(terminal.Read(screen => screen.PrimaryFrame.ToString()), "4/4");
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task ZoomAsync_AHeightFinder_TakesTheAlternateScreenAndLeavesTheLastFrameOnItsLines(bool returnsFirst)
    {
        ObservedTerminal terminal = Answering(top: 2);
        RecordingPart part = new();
        part.OnF5 = async token =>
        {
            FzfFinderSession session = part.Session;
            session.Display.IsZoomed = !session.Display.IsZoomed;
            session.Display.Fit(terminal.Size);
            await session.Screen.ZoomAsync(session.Display.IsZoomed, token);
        };
        FinderRun run = FinderRun.With([part], Files, ["--height=5", "--no-clear"], terminal);
        await run.SeesAsync("4/4");

        run.Press(Keys.F5);
        await terminal.SeesAsync(screen => screen.IsAlternateScreenActive && screen.Frame.RowText(9).StartsWith('>'));
        Assert.AreEqual(0, part.Session.Screen.TopRow);
        if (returnsFirst)
        {
            run.Press(Keys.F5);
            await terminal.SeesAsync(screen => !screen.IsAlternateScreenActive);
            Assert.AreEqual(2, part.Session.Screen.TopRow);
        }

        run.Type("lib");
        await run.SeesAsync("1/4");
        run.Press(Keys.Escape);

        Assert.AreEqual(130, await run.EndsAsync());
        Assert.IsFalse(terminal.Read(screen => screen.IsAlternateScreenActive));
        StringAssert.Contains(terminal.Read(screen => screen.PrimaryFrame.ToString()), "> lib");
    }

    [TestMethod]
    public async Task LendTerminalAsync_WhileZoomed_GivesAnEmptyAlternateScreenAndZoomsAgain()
    {
        ObservedTerminal terminal = Answering(top: 0);
        RecordingPart part = new();
        bool wasEmpty = false;
        part.OnF5 = async token =>
        {
            FzfFinderSession session = part.Session;
            session.Display.IsZoomed = true;
            session.Display.Fit(terminal.Size);
            await session.Screen.ZoomAsync(true, token);
            await session.LendTerminalAsync(
                _ =>
                {
                    wasEmpty = terminal.Read(screen => screen.IsAlternateScreenActive && string.IsNullOrWhiteSpace(screen.Frame.ToString()));
                    return ValueTask.CompletedTask;
                },
                token);
        };
        FinderRun run = FinderRun.With([part], Files, ["--height=5"], terminal);
        await run.SeesAsync("4/4");

        run.Press(Keys.F5);

        await terminal.SeesAsync(screen => screen.IsAlternateScreenActive && screen.Frame.RowText(8).Contains("4/4", StringComparison.Ordinal));
        Assert.IsTrue(wasEmpty);
        run.Interrupt();
        Assert.AreEqual(130, await run.EndsAsync());
        Assert.IsTrue(terminal.Read(screen => string.IsNullOrWhiteSpace(screen.PrimaryFrame.ToString())));
    }

    [TestMethod]
    public async Task RunAsync_InterruptedWhileTheTerminalIsAsked_RestoresIt()
    {
        RecordingPart part = new();
        ObservedTerminal terminal = FinderRun.ScreenOf(40, 10);
        FinderRun run = FinderRun.With([part], Files, ["--height=5"], terminal);
        await run.Terminal.SeesAsync(_ => terminal.Script.Writes.Count > 0);
        Assert.IsNull(part.Session.Screen.TopRow);

        run.Interrupt();

        Assert.AreEqual(130, await run.EndsAsync());
        Assert.IsFalse(terminal.Script.IsRawMode);
    }

    [TestMethod]
    [DataRow("--height=~100%", 2, 4)]
    [DataRow("--height=~3", 2, 3)]
    [DataRow("--height=~100%", 30, 10)]
    public async Task RunAsync_AdaptiveHeight_TakesTheRowsTheCandidatesNeed(string height, int lines, int rows)
    {
        ObservedTerminal terminal = Answering(top: 0);
        RecordingPart part = new();
        FinderRun run = FinderRun.With([part], [.. Enumerable.Range(0, lines).Select(number => $"line{number}")], [height], terminal);

        await run.SeesAsync($"{lines}/{lines}");

        Assert.AreEqual(rows, part.Session.Display.Size.Rows);
    }

    [TestMethod]
    [DataRow("right", 4)]
    [DataRow("up,3", 9)]
    [DataRow("up,50%", 8)]
    [DataRow("up,3,noborder", 7)]
    public async Task RunAsync_AdaptiveHeightWithAPreview_LeavesRoomForIt(string window, int rows)
    {
        ObservedTerminal terminal = Answering(top: 0);
        RecordingPart part = new();
        FinderRun run = FinderRun.With([part], ["one", "two"], ["--height=~100%", "--preview=x", "--preview-window=" + window], terminal);

        await run.SeesAsync("2/2");

        Assert.AreEqual(rows, part.Session.Display.Size.Rows);
    }

    [TestMethod]
    public async Task RunAsync_AdaptiveHeightWhileReading_StartsWhenTheHeightIsFull()
    {
        ObservedTerminal terminal = Answering(top: 0);
        ScriptedCandidates candidates = new ScriptedCandidates().Send("one");
        FinderRun run = FinderRun.Reading(candidates, terminal, "--height=~4");
        Assert.IsEmpty(terminal.Script.Writes);

        candidates.Send("two", "three");
        await run.Clock.ElapseAsync(TimeSpan.FromMilliseconds(10));
        await run.Clock.ElapseAsync(TimeSpan.FromMilliseconds(20));

        await run.SeesAsync("3/3", "one", "two");
    }

    [TestMethod]
    public async Task RunAsync_BordersAndLabels_AreDrawnAroundTheSections()
    {
        FinderRun run = FinderRun.Of(
            Files, "--style=full", "--border=sharp", "--border-label= all ", "--list-label= files ", "--header=top", "--header-border=inline", "--footer=end", "--footer-border=inline", "--layout=reverse");

        await run.SeesAsync("┌", " all ");
    }

    [TestMethod]
    [DataRow("--list-border=top", "--header-border=inline")]
    [DataRow("--list-border=rounded", "--header-lines-border=inline")]
    [DataRow("--list-border=rounded", "--footer-border=inline")]
    public async Task RunAsync_AnInlineSection_IsDrawnWithEveryListBorder(string listBorder, string sectionBorder)
    {
        FinderRun run = FinderRun.Of(["NAME", .. Files], "--header=top", "--header-lines=1", "--footer=end", listBorder, sectionBorder);

        await run.SeesAsync("4/4", "NAME");
    }

    [TestMethod]
    public async Task RunAsync_InlineHeaderToggled_TakesItsSeparatorAlong()
    {
        FinderRun run = FinderRun.Of(Files, "--list-border", "--header=top", "--header-border=inline", "--bind=ctrl-t:toggle-header");
        await run.SeesAsync("4/4", "├" + new string('─', 38) + "┤");

        run.Press(Keys.Ctrl('t'));

        await run.Terminal.SeesAsync(screen => !screen.Frame.ToString().Contains('├', StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task RunAsync_ReverseLayout_PutsTheListUnderThePrompt()
    {
        FinderRun run = FinderRun.Of(Files, "--layout=reverse", "--header-lines=1");

        await run.SeesAsync("3/3");

        CollectionAssert.AreEqual(
            new[] { ">", "  3/3 " + new string('─', 33), "  src/main.rs", "▌ src/lib.rs", "▌ README.md", "▌ src/map.rs", "", "", "", "" },
            run.Rows());
    }

    // fzf 0.76.0 shows only the ellipsis of its prompt on one row of three columns (measured 2026-12-21).
    [TestMethod]
    public async Task RunAsync_ATinyTerminal_DrawsWhatFits()
    {
        FinderRun run = FinderRun.With([], Files, [], FinderRun.ScreenOf(3, 1));
        await run.SeesAsync("·");

        run.Press(Keys.Escape);

        Assert.AreEqual(130, await run.EndsAsync());
    }

    [TestMethod]
    public async Task RunAsync_WindowsRules_TakeSharpBorders()
    {
        ObservedTerminal terminal = FinderRun.ScreenOf(40, 10);
        using MemoryStream output = new();
        FzfFinderRequest request = new(FinderRun.OptionsOf("--border"), terminal, new ScriptedCandidates().Send("one").End(), output) { IsWindows = true, ReadEnvironmentVariable = _ => null };
        Task<int> running = FzfFinder.RunAsync(request, CancellationToken.None);
        await terminal.SeesAsync(screen => screen.Frame.ToString().Contains('┌') && screen.Frame.ToString().Contains("1/1"));

        terminal.Script.Enqueue(Keys.Escape);

        Assert.AreEqual(130, await running.WaitAsync(FinderRun.Patience));
    }

    [TestMethod]
    [DataRow(false, 2)]
    [DataRow(true, 1)]
    public async Task RunAsync_InAppleTerminal_AsksOnlyWhereTheCursorIs(bool isFullscreen, int positions)
    {
        ObservedTerminal terminal = FinderRun.ScreenOf(40, 10);
        terminal.Script.Enqueue(Enumerable.Repeat<FzfTerminalEvent>(new FzfCursorPositionEvent(0, 0), positions).ToArray());
        using MemoryStream output = new();
        FzfFinderRequest request = new(FinderRun.OptionsOf(isFullscreen ? [] : ["--height=5"]), terminal, new ScriptedCandidates().Send("one").End(), output)
        {
            ReadEnvironmentVariable = name => name == "TERM_PROGRAM" ? "Apple_Terminal" : null,
        };
        Task<int> running = FzfFinder.RunAsync(request, CancellationToken.None);
        await terminal.SeesAsync(screen => screen.Frame.ToString().Contains("1/1"));

        terminal.Script.Enqueue(Keys.Escape);

        Assert.AreEqual(130, await running.WaitAsync(FinderRun.Patience));
        string written = System.Text.Encoding.UTF8.GetString(terminal.Script.WrittenBytes());
        StringAssert.Contains(written, "\u001b[6n\u001b[0m");
        Assert.IsFalse(written.Contains("\u001b[?2004$p", StringComparison.Ordinal));
    }

    private static ObservedTerminal Answering(int top)
    {
        ObservedTerminal terminal = FinderRun.ScreenOf(40, 10);
        terminal.Script.Enqueue(new FzfCursorPositionEvent(top, 0), new FzfCursorPositionEvent(top, 0), new FzfCursorPositionEvent(top, 0));
        return terminal;
    }
}
