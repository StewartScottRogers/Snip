using System.Globalization;
using System.Text;
using Snip.Conformance.PseudoTerminal;
using Snip.Fzf.Terminal.Model;

namespace Snip.Conformance.Fzf.Interactive;

/// <summary>
/// Runs <c>snip fuzzy</c> and the pinned fzf 0.76.0 on a pseudo-terminal with the options that change how the finder
/// looks: layout, height, borders, margins, the info line, the prompt, header, footer, style, colours, wrapping, gaps
/// and the scrollbar; then with wide and long candidates, and with a terminal resized while the finder runs. Each case
/// compares what <see cref="FzfFinderComparer"/> compares, then checks fzf's own screen, so a case that never reached
/// its point fails. Linux only: Inconclusive elsewhere and when <c>SNIP_UPSTREAM_FZF</c> is unset.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class FzfLayoutTests
{
    // The last of the five candidates to be read, so the list is whole once it shows.
    private const string LastCandidate = "Main.go";

    /// <summary>Gets or sets the running test's context.</summary>
    public required TestContext TestContext { get; set; }

    [TestMethod]
    [DataRow("--layout=reverse", ">", "")]
    [DataRow("--layout=reverse-list", "▌ src/main.rs", ">")]
    public async Task Layout_PlacesThePromptAndList_MatchesFzf(string option, string firstRow, string lastRow)
    {
        PtyScript script = WaitForWholeScreen("  5/5 ─", LastCandidate).Press("down").WaitForCurrentLine("src/sub/lib.rs").Press("esc");

        PtyResult fzf = await CompareAsync(new FzfFinderCase(option), script);

        AssertRow(firstRow, fzf, 0);
        AssertRow(lastRow, fzf, 23);
    }

    [TestMethod]
    [DataRow("--height=40%", 11)]
    [DataRow("--height=10", 9)]
    [DataRow("--height=~100%", 6)]
    [DataRow("--height=~40%", 6)]
    [DataRow("--height=10", 1, "--layout=reverse", "--border")]
    public async Task Height_DrawsInlineWhileOpen_MatchesFzf(string height, int promptRow, params string[] options)
    {
        // The finder asks for the cursor position before it draws; PtySession answers.
        FzfFinderCase finderCase = new([height, .. options]) { EndsWhileOpen = true };
        PtyScript script = AddWaitForWholeScreen(new PtyScript { ExitTimeout = TimeSpan.Zero }, "  5/5 ─", LastCandidate);

        PtyResult fzf = await CompareAsync(finderCase, script);

        Assert.AreEqual(">", fzf.PrimaryFrame.RowText(promptRow).Trim(' ', '│'));
        Assert.IsGreaterThanOrEqualTo(0, fzf.TerminalOutput.Span.IndexOf("\u001b[6n"u8));
    }

    [TestMethod]
    [DataRow("enter", 0, "src/main.rs\n")]
    [DataRow("esc", 130, "")]
    public async Task Height_ExitErasesTheFinder_MatchesFzf(string key, int exitCode, string output)
    {
        PtyResult fzf = await CompareAsync(new FzfFinderCase("--height=10"), WaitForWholeScreen("  5/5 ─", LastCandidate).Press(key));

        Assert.AreEqual(exitCode, fzf.ExitCode);
        Assert.AreEqual(output, Encoding.UTF8.GetString(fzf.StandardOutput.Span));
        Assert.AreEqual(new ScreenFrame(FzfFinderCase.StandardSize), fzf.FinalFrame);
    }

    [TestMethod]
    [DataRow("rounded", "╭", "╯")]
    [DataRow("sharp", "┌", "┘")]
    [DataRow("bold", "┏", "┛")]
    [DataRow("double", "╔", "╝")]
    [DataRow("block", "▛", "▟")]
    [DataRow("thinblock", "🭽", "🭿")]
    [DataRow("dashed", "╭", "╯")]
    [DataRow("horizontal", "─", "─")]
    [DataRow("vertical", "│", "│")]
    [DataRow("line", " ", " ")]
    [DataRow("top", "─", " ")]
    [DataRow("bottom", " ", "─")]
    [DataRow("left", "│", " ")]
    [DataRow("right", " ", "│")]
    [DataRow("none", " ", " ")]
    public async Task Border_DrawsItsStyleAndLabel_MatchesFzf(string style, string topLeft, string bottomRight)
    {
        PtyResult fzf = await CompareWholeScreenAsync(new FzfFinderCase($"--border={style}", "--border-label= files "), "  5/5 ─", LastCandidate);

        Assert.AreEqual(topLeft, fzf.FinalFrame[0, 0].Grapheme);
        Assert.AreEqual(bottomRight, fzf.FinalFrame[23, 79].Grapheme);

        // A border without a horizontal edge has nowhere to write the label.
        bool hasHorizontalEdge = style is not ("vertical" or "line" or "left" or "right" or "none");
        Assert.AreEqual(hasHorizontalEdge, fzf.FinalFrame.ToString().Contains(" files ", StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow(21, "    >", "--margin=2,5%")]
    [DataRow(20, "    >", "--padding=1,2,3,4")]
    [DataRow(20, " │   >", "--margin=1", "--padding=1,2", "--border")]
    public async Task MarginAndPadding_MoveThePromptInwards_MatchesFzf(int promptRow, string prompt, params string[] options)
    {
        PtyResult fzf = await CompareWholeScreenAsync(new FzfFinderCase(options), "  5/5 ─", LastCandidate);

        Assert.StartsWith(prompt + " ", fzf.FinalFrame.RowText(promptRow));
    }

    [TestMethod]
    [DataRow("inline", 23, ">   < 5/5 ─")]
    [DataRow("inline-right", 23, " 5/5 ")]
    [DataRow("right", 22, "─ 5/5 ")]
    public async Task Info_PlacesTheCount_MatchesFzf(string style, int row, string text)
    {
        PtyResult fzf = await CompareWholeScreenAsync(new FzfFinderCase($"--info={style}"), text, LastCandidate);

        Assert.Contains(text, fzf.FinalFrame.RowText(row));
    }

    [TestMethod]
    public async Task InfoHidden_ShowsNoCount_MatchesFzf()
    {
        PtyResult fzf = await CompareWholeScreenAsync(new FzfFinderCase("--info=hidden"), LastCandidate);

        Assert.DoesNotContain("5/5", fzf.FinalFrame.ToString());
    }

    [TestMethod]
    [DataRow("--prompt=find: ", 23, "find:")]
    [DataRow("--ghost=Type a name", 23, "> Type a name")]
    [DataRow("--pointer=>>", 21, ">> src/main.rs")]
    public async Task PromptGhostAndPointer_ShowTheirText_MatchesFzf(string option, int row, string text) =>
        AssertRow(text, await CompareWholeScreenAsync(new FzfFinderCase(option), "  5/5 ─", LastCandidate), row);

    [TestMethod]
    public async Task Marker_ShowsOnAMarkedLine_MatchesFzf()
    {
        PtyScript script = WaitForWholeScreen("  5/5 (0) ─", LastCandidate)
            .Press("btab").WaitForCount("5/5 (1)").WaitForCurrentLine("src/sub/lib.rs").Press("esc");

        AssertRow("▌*src/main.rs", await CompareAsync(new FzfFinderCase("--multi", "--marker=*"), script), 21);
    }

    [TestMethod]
    [DataRow("4/4", 21, "--header=Pick a file", "--header-lines=1")]
    [DataRow("4/4", 23, "--header=Pick a file", "--header-lines=1", "--header-first")]
    [DataRow("5/5", 20, "--header=Pick a file\nor two")]
    [DataRow("5/5", 23, "--header=Pick a file", "--header-first")]
    public async Task Header_ShowsBesideTheList_MatchesFzf(string count, int headerRow, params string[] options)
    {
        PtyResult fzf = await CompareWholeScreenAsync(new FzfFinderCase(options), $"  {count} ─", LastCandidate, "Pick a file", "src/main.rs");

        AssertRow("  Pick a file", fzf, headerRow);
    }

    [TestMethod]
    [DataRow(0, "--footer=Enter accepts")]
    [DataRow(23, "--footer=Enter accepts", "--layout=reverse")]
    public async Task Footer_ShowsAcrossTheListFromThePrompt_MatchesFzf(int footerRow, params string[] options) =>
        AssertRow("  Enter accepts", await CompareWholeScreenAsync(new FzfFinderCase(options), "  5/5 ─", LastCandidate, "Enter accepts"), footerRow);

    [TestMethod]
    [DataRow(20)]
    [DataRow(17, "--header=Pick a file", "--footer=Enter accepts")]
    public async Task StyleFull_DrawsEachSectionInItsBorder_MatchesFzf(int listBottomRow, params string[] options)
    {
        PtyResult fzf = await CompareWholeScreenAsync(new FzfFinderCase(["--style=full", .. options]), " 5/5 │", LastCandidate);

        Assert.AreEqual("╰", fzf.FinalFrame[listBottomRow, 0].Grapheme);
        Assert.AreEqual("╭", fzf.FinalFrame[21, 0].Grapheme);
    }

    [TestMethod]
    [DataRow("--color=dark", "Default 0 on Default 0, None", "Ansi 151 on Ansi 236, Bold")]
    [DataRow("--color=light", "Default 0 on Default 0, None", "Ansi 23 on Ansi 251, Bold")]
    [DataRow("--color=bw", "Default 0 on Default 0, None", "Default 0 on Default 0, Bold, Underline, Reverse")]
    [DataRow("--color=fg:1,bg:#102030", "Ansi 1 on Rgb 1056816, None", "Ansi 151 on Ansi 236, Bold")]
    [DataRow("--no-color", "Default 0 on Default 0, None", "Default 0 on Default 0, Bold, Underline, Reverse")]
    public async Task Color_StylesEverySection_MatchesFzf(string option, string plainStyle, string currentMatchStyle)
    {
        FzfFinderCase finderCase = new(option, "--query=main", "--header=Pick a file", "--border");

        PtyResult fzf = await CompareWholeScreenAsync(finderCase, "  2/5 ─", LastCandidate);

        // The s of src/main.rs, then the M of Main.go, the current line.
        Assert.AreEqual(plainStyle, DescribeStyle(fzf.FinalFrame[18, 4]));
        Assert.AreEqual(currentMatchStyle, DescribeStyle(fzf.FinalFrame[19, 4]));
    }

    [TestMethod]
    public async Task NoColorVariable_TurnsColoursOff_MatchesFzf()
    {
        FzfFinderCase finderCase = new("--query=main") { Environment = new Dictionary<string, string?> { ["NO_COLOR"] = "1" } };

        PtyResult fzf = await CompareWholeScreenAsync(finderCase, "  2/5 ─", LastCandidate);

        Assert.AreEqual("Default 0 on Default 0, Bold, Underline, Reverse", DescribeStyle(fzf.FinalFrame[21, 2]));
    }

    [TestMethod]
    [DataRow(21, "▌ part1-part2-part3-part4-part5-part6-part7-part8-part9-part10-part11-part12-··")]
    [DataRow(21, "▌ ↳ 4-part35-part36-part37-part38-part39-part40-last", "--wrap")]
    [DataRow(20, "▌ ··-part31-part32-part33-part34-part35-part36-part37-part38-part39-part40-last", "--query=last")]
    public async Task LongCandidate_IsCutScrolledOrWrapped_MatchesFzf(int row, string text, params string[] options)
    {
        string candidate = string.Join('-', Enumerable.Range(1, 40).Select(number => string.Create(CultureInfo.InvariantCulture, $"part{number}"))) + "-last";
        FzfFinderCase finderCase = new(options) { Candidates = Encoding.ASCII.GetBytes($"{candidate}\nlast\n") };

        AssertRow(text, await CompareWholeScreenAsync(finderCase, "  2/2 ─", "▌ last "), row);
    }

    [TestMethod]
    [DataRow("--gap", 19)]
    [DataRow("--gap=2", 18)]
    public async Task Gap_SeparatesTheCandidates_MatchesFzf(string option, int secondCandidateRow) =>
        AssertRow("▌ src/sub/lib.rs", await CompareWholeScreenAsync(new FzfFinderCase(option), "  5/5 ─", LastCandidate), secondCandidateRow);

    [TestMethod]
    [DataRow("│")]
    [DataRow("#", "--scrollbar=#")]
    [DataRow(" ", "--no-scrollbar")]
    public async Task Scrollbar_FollowsTheScrolledList_MatchesFzf(string thumb, params string[] options)
    {
        string candidates = string.Concat(Enumerable.Range(1, 30).Select(number => string.Create(CultureInfo.InvariantCulture, $"line {number}\n")));
        FzfFinderCase finderCase = new(options) { Size = FzfFinderCase.SmallSize, Candidates = Encoding.ASCII.GetBytes(candidates) };
        PtyScript script = WaitForWholeScreen("  30/30 ─", "line 8 ").Press("page-up").WaitForCurrentLine("line 8")
            .Press("page-up").WaitForCurrentLine("line 15").Press("esc");

        PtyResult fzf = await CompareAsync(finderCase, script);

        Assert.AreEqual(thumb, fzf.FinalFrame[4, 39].Grapheme);
    }

    [TestMethod]
    [DataRow("  4/4 ─", 4, "▌ 広い広い広い広い広い広い広い広い広··")]
    [DataRow("  2/4 ─", 6, "▌ ··広い広い広い広い広い広い広い広い語", "--query=語")]
    public async Task WideCharacters_AreCutAtWholeCharacters_MatchesFzf(string count, int row, string text, params string[] options)
    {
        FzfFinderCase finderCase = new(options)
        {
            Size = FzfFinderCase.SmallSize,
            Candidates = Encoding.UTF8.GetBytes($"日本語.txt\n한국어 text\n🎉 party\n{string.Concat(Enumerable.Repeat("広い", 15))}語\n"),
        };

        AssertRow(text, await CompareWholeScreenAsync(finderCase, count, "日本語.txt", "広い"), row);
    }

    [TestMethod]
    [DataRow(40, 10, 80, 24)]
    [DataRow(80, 24, 40, 10)]
    public async Task Resize_RedrawsForTheNewSize_MatchesFzf(int columns, int rows, int newColumns, int newRows)
    {
        // Only the narrow terminal cuts these 60 characters short, so each size shows a text the other cannot.
        string whole = new('x', 60);
        const string Cut = "xx··";
        string before = columns < whole.Length ? Cut : whole;
        string after = newColumns < whole.Length ? Cut : whole;
        FzfFinderCase finderCase = new() { Size = new TerminalSize(columns, rows), Candidates = Encoding.ASCII.GetBytes($"short\n{whole}\n") };
        PtyScript script = AddWaitForWholeScreen(
            WaitForWholeScreen("  2/2 ─", before).Resize(new TerminalSize(newColumns, newRows)),
            "  2/2 ─",
            after);

        PtyResult fzf = await CompareAsync(finderCase, script.Press("esc"));

        Assert.AreEqual(new TerminalSize(newColumns, newRows), fzf.FinalFrame.Size);
        Assert.Contains(after, fzf.FinalFrame.RowText(newRows - 4));
    }

    private static PtyScript WaitForWholeScreen(params string[] texts) => AddWaitForWholeScreen(new PtyScript(), texts);

    // The count and the list are drawn at different moments, and a spinner turns until all input is read, so the
    // screen is whole once it shows every text and no spinner.
    private static PtyScript AddWaitForWholeScreen(PtyScript script, params string[] texts) => script.WaitForScreen(
        frame =>
        {
            string screen = frame.ToString();
            return texts.All(text => screen.Contains(text, StringComparison.Ordinal)) && !screen.Any(character => character is >= '\u2800' and <= '\u28ff');
        },
        $"'{string.Join("', '", texts)}' and no spinner");

    private static void AssertRow(string text, PtyResult fzf, int row) => Assert.AreEqual(text, fzf.FinalFrame.RowText(row).TrimEnd(' ', '│'));

    private static string DescribeStyle(ScreenCell cell) => string.Create(
        CultureInfo.InvariantCulture,
        $"{cell.Style.Foreground.Kind} {cell.Style.Foreground.Value} on {cell.Style.Background.Kind} {cell.Style.Background.Value}, {cell.Style.Attributes}");

    private Task<PtyResult> CompareWholeScreenAsync(FzfFinderCase finderCase, params string[] texts) =>
        CompareAsync(finderCase, WaitForWholeScreen(texts).Press("esc"));

    private Task<PtyResult> CompareAsync(FzfFinderCase finderCase, PtyScript script) =>
        FzfFinderComparer.AssertMatchesFzfAsync(finderCase, script, TestContext.CancellationToken);
}
