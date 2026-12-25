using System.Globalization;
using System.Text;
using Snip.Conformance.PseudoTerminal;
using Snip.Fzf.Terminal.Model;

namespace Snip.Conformance.Fzf.Interactive;

/// <summary>
/// Runs <c>snip fuzzy</c> and the pinned fzf 0.76.0 on a pseudo-terminal in the default layout: the first screen, typing,
/// moving, accepting and aborting. Each case compares what <see cref="FzfFinderComparer"/> compares, then checks
/// fzf's own result, so a case that never reached its point fails. Linux only: Inconclusive elsewhere and when
/// <c>SNIP_UPSTREAM_FZF</c> is unset.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class FzfDefaultScreenTests
{
    /// <summary>Gets or sets the running test's context.</summary>
    public required TestContext TestContext { get; set; }

    [TestMethod]
    [DataRow(80, 24)]
    [DataRow(40, 10)]
    public async Task FirstScreen_ShowsEveryCandidate_MatchesFzf(int columns, int rows)
    {
        FzfFinderCase finderCase = new() { Size = new TerminalSize(columns, rows) };

        PtyResult fzf = await CompareAsync(finderCase, new PtyScript().WaitForCount("5/5").Press("esc"));

        Assert.AreEqual("▌ src/main.rs", fzf.FinalFrame.RowText(rows - 3).TrimEnd());
        Assert.AreEqual("▌ Main.go", fzf.FinalFrame.RowText(rows - 7).TrimEnd());
    }

    [TestMethod]
    public async Task TypedQuery_FiltersAndHighlights_MatchesFzf()
    {
        PtyResult fzf = await CompareAsync(new FzfFinderCase(), TypeMain().Press("esc"));

        Assert.AreEqual("> main", fzf.FinalFrame.RowText(23).TrimEnd());
    }

    [TestMethod]
    public async Task Backspace_WidensTheQuery_MatchesFzf()
    {
        // "mai" and "ma" still match the same two lines; "m" also matches docs/readme.md.
        PtyScript script = TypeMain().Press("bspace").WaitForMatchedCharacters(6)
            .Press("bspace").WaitForMatchedCharacters(4)
            .Press("bspace").WaitForMatchedCharacters(3).WaitForCount("3/5").Press("esc");

        PtyResult fzf = await CompareAsync(new FzfFinderCase(), script);

        Assert.AreEqual("> m", fzf.FinalFrame.RowText(23).TrimEnd());
    }

    [TestMethod]
    public async Task UpAndDown_MoveTheCursor_MatchesFzf()
    {
        PtyScript script = new PtyScript().WaitForCount("5/5").Press("up").Press("up").WaitForCurrentLine("docs/readme.md")
            .Press("down").WaitForCurrentLine("src/sub/lib.rs").Press("enter");

        PtyResult fzf = await CompareAsync(new FzfFinderCase(), script);

        AssertAccepted("src/sub/lib.rs\n", fzf);
    }

    [TestMethod]
    public async Task PageKeys_ScrollALongList_MatchesFzf()
    {
        string candidates = string.Concat(Enumerable.Range(1, 30).Select(number => string.Create(CultureInfo.InvariantCulture, $"line {number}\n")));
        FzfFinderCase finderCase = new() { Size = FzfFinderCase.SmallSize, Candidates = Encoding.ASCII.GetBytes(candidates) };
        PtyScript script = new PtyScript().WaitForCount("30/30").Press("page-up").WaitForCurrentLine("line 8")
            .Press("page-up").WaitForCurrentLine("line 15").Press("page-down").WaitForCurrentLine("line 8").Press("enter");

        PtyResult fzf = await CompareAsync(finderCase, script);

        AssertAccepted("line 8\n", fzf);
    }

    [TestMethod]
    public async Task Enter_PrintsTheCurrentLine_MatchesFzf() =>
        AssertAccepted("src/main.rs\n", await CompareAsync(new FzfFinderCase(), new PtyScript().WaitForCount("5/5").Press("enter")));

    [TestMethod]
    [DataRow("esc")]
    [DataRow("ctrl-c")]
    public async Task AbortKey_ExitsWith130AndPrintsNothing_MatchesFzf(string key)
    {
        PtyResult fzf = await CompareAsync(new FzfFinderCase(), TypeMain().Press(key));

        Assert.AreEqual(130, fzf.ExitCode);
        Assert.IsTrue(fzf.StandardOutput.IsEmpty);
    }

    [TestMethod]
    public async Task EnterWithoutAMatch_ExitsWithOne_MatchesFzf()
    {
        PtyScript script = new PtyScript().WaitForCount("5/5").Type("zzz").WaitForText("> zzz").WaitForCount("0/5").Press("enter");

        PtyResult fzf = await CompareAsync(new FzfFinderCase(), script);

        Assert.AreEqual(1, fzf.ExitCode);
        Assert.IsTrue(fzf.StandardOutput.IsEmpty);
    }

    [TestMethod]
    public async Task Query_StartsWithTheText_MatchesFzf()
    {
        PtyScript script = new PtyScript().WaitForText("> main").WaitForCount("2/5").WaitForMatchedCharacters(8).Press("enter");

        AssertAccepted("Main.go\n", await CompareAsync(new FzfFinderCase("-q", "main"), script));
    }

    [TestMethod]
    [DataRow("-1", "json", 0, "data.json\n")]
    [DataRow("-0", "zzz", 1, "")]
    public async Task Select1OrExit0_SettledByTheQuery_EndsWithoutAScreen_MatchesFzf(string option, string query, int exitCode, string output)
    {
        PtyResult fzf = await CompareAsync(new FzfFinderCase(option, "-q", query), new PtyScript());

        Assert.AreEqual(exitCode, fzf.ExitCode);
        Assert.AreEqual(output, Encoding.UTF8.GetString(fzf.StandardOutput.Span));
        Assert.AreEqual(new ScreenFrame(FzfFinderCase.StandardSize), fzf.FinalFrame);
    }

    [TestMethod]
    [DataRow("-1")]
    [DataRow("-0")]
    public async Task Select1OrExit0_SeveralMatches_ShowsTheFinder_MatchesFzf(string option)
    {
        PtyScript script = new PtyScript().WaitForCount("2/5").WaitForMatchedCharacters(8).Press("enter");

        AssertAccepted("Main.go\n", await CompareAsync(new FzfFinderCase(option, "-q", "main"), script));
    }

    [TestMethod]
    [DataRow("--print-query", "enter", "main\nMain.go\n")]
    [DataRow("--expect=ctrl-a", "ctrl-a", "ctrl-a\nMain.go\n")]
    [DataRow("--expect=ctrl-a", "enter", "\nMain.go\n")]
    [DataRow("--print0", "enter", "Main.go\0")]
    public async Task OutputOption_ShapesWhatIsPrinted_MatchesFzf(string option, string key, string output) =>
        AssertAccepted(output, await CompareAsync(new FzfFinderCase(option), TypeMain().Press(key)));

    [TestMethod]
    public async Task Multi_TabAndShiftTabMarkLines_MatchesFzf()
    {
        // Tab marks and moves down, which the first line stops; shift-tab marks and moves up.
        PtyScript script = new PtyScript().WaitForCount("5/5 (0)")
            .Press("btab").WaitForCount("5/5 (1)").WaitForCurrentLine("src/sub/lib.rs")
            .Press("btab").WaitForCount("5/5 (2)").WaitForCurrentLine("docs/readme.md")
            .Press("tab").WaitForCount("5/5 (3)").WaitForCurrentLine("src/sub/lib.rs").Press("enter");

        AssertAccepted("src/main.rs\nsrc/sub/lib.rs\ndocs/readme.md\n", await CompareAsync(new FzfFinderCase("-m"), script));
    }

    [TestMethod]
    public async Task Tac_ReversesTheList_MatchesFzf()
    {
        PtyScript script = new PtyScript().WaitForCount("5/5").WaitForCurrentLine("Main.go").Press("enter");

        AssertAccepted("Main.go\n", await CompareAsync(new FzfFinderCase("--tac"), script));
    }

    [TestMethod]
    public async Task NoSort_KeepsTheInputOrder_MatchesFzf() =>
        AssertAccepted("src/main.rs\n", await CompareAsync(new FzfFinderCase("--no-sort"), TypeMain().Press("enter")));

    [TestMethod]
    public async Task Read0_SplitsAtNulAndShowsALineFeed_MatchesFzf()
    {
        FzfFinderCase finderCase = new("--read0") { Candidates = Encoding.ASCII.GetBytes("first\nsecond\0third\0") };
        PtyScript script = new PtyScript().WaitForCount("2/2").WaitForText("second").Press("enter");

        AssertAccepted("first\nsecond\n", await CompareAsync(finderCase, script));
    }

    [TestMethod]
    public async Task Ansi_ShowsTheCandidatesColours_MatchesFzf()
    {
        FzfFinderCase finderCase = new("--ansi")
        {
            Candidates = Encoding.ASCII.GetBytes("\u001b[31mred\u001b[0m main\n\u001b[1;38;5;45mbold\u001b[0m plain\n\u001b[4;48;2;16;32;48munder\u001b[0mline\n"),
        };

        PtyResult fzf = await CompareAsync(finderCase, new PtyScript().WaitForCount("3/3").Press("enter"));

        AssertAccepted("red main\n", fzf);
        Assert.AreEqual(TerminalColour.FromAnsi(45), fzf.FinalFrame[20, 2].Style.Foreground);
    }

    [TestMethod]
    [DataRow("caf\u00e9", 16)]
    [DataRow("e\u0301", 5, "--ansi")]
    public async Task AccentedLetter_HighlightsBothSpellings_MatchesFzf(string query, int matchedCharacters, params string[] options)
    {
        FzfFinderCase finderCase = new([.. options, "--no-sort", "-q", query, "--preview=printf %s {} | od -An -tx1", "--preview-window=right,40%"])
        {
            Candidates = Encoding.UTF8.GetBytes("cafe\u0301 noir\nun caf\u00e9\ncafe\u0301\u0323s\nx\u0301cafe\u0301\ncafe\nxe\u0301y\n"),
        };

        PtyScript script = new PtyScript().WaitForMatchedCharacters(matchedCharacters).WaitForEndedPreview("63 61 66 65 cc 81").Press("enter");

        AssertAccepted("cafe\u0301 noir\n", await CompareAsync(finderCase, script));
    }

    [TestMethod]
    public async Task InputEndsLate_ShowsTheLoadingMarkerUntilThen_MatchesFzf()
    {
        FzfFinderCase finderCase = new()
        {
            Candidates = Encoding.ASCII.GetBytes("src/main.rs\nsrc/sub/lib.rs\n"),
            LateCandidates = Encoding.ASCII.GetBytes("docs/readme.md\n"),
        };

        PtyResult fzf = await FzfFinderComparer.AssertMatchesFzfAsync(
            finderCase,
            folder => new PtyScript().WaitForScreen(ShowsLoadingMarker, "the loading marker before 2/2")
                .CreateFile(Path.Combine(folder, FzfFinderComparer.LateCandidatesSignal))
                .WaitForCount("3/3").Press("enter"),
            TestContext.CancellationToken);

        AssertAccepted("src/main.rs\n", fzf);
    }

    [TestMethod]
    public async Task NoControllingTerminal_ExitsWithTwoAndSaysWhy_MatchesFzf()
    {
        string fzf = FzfFinderComparer.RequireFzf();

        ProcessResult upstream = await RunWithoutTerminalAsync(fzf);
        ProcessResult snip = await RunWithoutTerminalAsync(FzfFinderComparer.SnipExecutablePath, "fuzzy");

        Assert.AreEqual(string.Empty, ProcessResultComparer.DescribeDifferences(upstream, snip));
        Assert.AreEqual(2, upstream.ExitCode);
        Assert.AreEqual("inappropriate ioctl for device\n", Encoding.UTF8.GetString(upstream.StandardError.Span));
    }

    // Both lines that match, Main.go and src/main.rs, have four matched characters.
    private static PtyScript TypeMain() =>
        new PtyScript().WaitForCount("5/5").Type("main").WaitForText("> main").WaitForCount("2/5").WaitForMatchedCharacters(8);

    // The marker is a braille character that turns, in the info line's first column.
    private static bool ShowsLoadingMarker(ScreenFrame frame) =>
        frame.RowText(frame.Size.Rows - 2) is [>= '\u2800' and <= '\u28ff', ' ', '2', '/', '2', ' ', ..];

    private static void AssertAccepted(string output, PtyResult fzf)
    {
        Assert.AreEqual(output, Encoding.UTF8.GetString(fzf.StandardOutput.Span));
        Assert.AreEqual(0, fzf.ExitCode);
    }

    private Task<PtyResult> CompareAsync(FzfFinderCase finderCase, PtyScript script) =>
        FzfFinderComparer.AssertMatchesFzfAsync(finderCase, script, TestContext.CancellationToken);

    private Task<ProcessResult> RunWithoutTerminalAsync(params string[] commandLine)
    {
        ProcessCommand command = new("setsid", ["--wait", .. commandLine], Path.GetTempPath())
        {
            StandardInput = new FzfFinderCase().Candidates,
            Environment = new Dictionary<string, string?> { ["FZF_DEFAULT_OPTS"] = string.Empty, ["FZF_DEFAULT_OPTS_FILE"] = string.Empty },
        };
        return new ChildProcessRunner().RunAsync(command, TestContext.CancellationToken);
    }
}
