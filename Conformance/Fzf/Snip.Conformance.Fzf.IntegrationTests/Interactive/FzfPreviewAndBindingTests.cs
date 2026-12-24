using System.Text;
using Snip.Conformance.PseudoTerminal;
using Snip.Fzf.Terminal.Model;

namespace Snip.Conformance.Fzf.Interactive;

/// <summary>
/// Runs <c>snip fuzzy</c> and the pinned fzf 0.76.0 on a pseudo-terminal with a preview window, key and event bindings,
/// <c>execute</c>, <c>become</c>, <c>reload</c> and <c>--history</c>. Each case but <c>--listen</c>'s compares what
/// <see cref="FzfFinderComparer"/> compares, then checks fzf's own result, so a case that never reached its point fails.
/// Linux only: Inconclusive elsewhere and when <c>SNIP_UPSTREAM_FZF</c> is unset.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class FzfPreviewAndBindingTests
{
    private const string EchoPreview = "--preview=echo preview of {}";

    private const string FirstPreview = "preview of src/main.rs";

    private const string SecondPreview = "preview of src/sub/lib.rs";

    /// <summary>Gets or sets the running test's context.</summary>
    public required TestContext TestContext { get; set; }

    [TestMethod]
    [DataRow("right", 1, 42)]
    [DataRow("down", 13, 2)]
    [DataRow("up", 1, 2)]
    [DataRow("left", 1, 2)]
    public async Task Preview_FollowsTheCurrentLine_MatchesFzf(string position, int previewRow, int previewColumn)
    {
        PtyScript script = new PtyScript().WaitForCount("5/5").WaitForEndedPreview(FirstPreview)
            .Press("up").WaitForEndedPreview(SecondPreview);
        script = WaitForCurrentLineBesidePreview(script, "src/sub/lib.rs").Press("esc");

        PtyResult fzf = await CompareAsync(new FzfFinderCase(EchoPreview, $"--preview-window={position}"), script);

        Assert.AreEqual((previewRow, previewColumn), FindText(fzf.FinalFrame, SecondPreview));
    }

    /// <summary>The finder draws its list, runs its preview and ends on Escape also when the program that starts it ignores <c>SIGCHLD</c> (ADR-0417).</summary>
    [TestMethod]
    public async Task Preview_StartedWithChildExitSignalIgnored_MatchesFzf()
    {
        PtyScript script = new PtyScript().WaitForCount("5/5").WaitForEndedPreview(FirstPreview).Press("esc");

        PtyResult fzf = await CompareAsync(new FzfFinderCase(EchoPreview) { StartsWithChildExitSignalIgnored = true }, script);

        Assert.AreEqual(130, fzf.ExitCode);
    }

    /// <summary>Programs named like those the finder starts, put in the current directory, do not run (ADR-0380).</summary>
    /// <param name="action">What starts a shell.</param>
    [TestMethod]
    [DataRow("become(echo became)")]
    [DataRow("execute-silent(echo a > done)+become(cat done)")]
    public async Task ShellOfTheCurrentDirectory_DoesNotRun_MatchesFzf(string action) =>
        await AssertPlantedDoesNotRunAsync(["--bind", "ctrl-t:" + action], "/usr/bin:/bin", "sh", "stty", "tput");

    /// <summary>fzf refuses a program that an empty or relative directory of <c>PATH</c> gives, with exit code 127.</summary>
    /// <param name="searchPath">The value of <c>PATH</c>.</param>
    [TestMethod]
    [DataRow("/usr/bin:/bin")]
    [DataRow(":/usr/bin:/bin")]
    [DataRow(".:/usr/bin:/bin")]
    public async Task WithShellOfTheCurrentDirectory_IsRefused_MatchesFzf(string searchPath) =>
        Assert.AreEqual(127, (await AssertPlantedDoesNotRunAsync(["--with-shell", "planted -c", "--bind", "ctrl-t:become(echo became)"], searchPath, "planted", "tput")).ExitCode);

    // No SHELL, so that the shell is sh; and a terminal without 256 colours in its name, for which tput is asked.
    private async Task<PtyResult> AssertPlantedDoesNotRunAsync(string[] arguments, string searchPath, params string[] names)
    {
        FzfFinderCase finderCase = new(arguments)
        {
            Environment = new Dictionary<string, string?> { ["SHELL"] = null, ["PATH"] = searchPath, ["TERM"] = "xterm" },
        };
        List<string> marks = [];
        PtyResult fzf = await FzfFinderComparer.AssertMatchesFzfAsync(finderCase, folder => Plant(folder, names, marks), TestContext.CancellationToken);

        Assert.IsEmpty(marks.Where(File.Exists));
        return fzf;
    }

    // Each program leaves a file beside the folder, which is gone once its run has ended.
    private PtyScript Plant(string folder, string[] names, List<string> marks)
    {
        string mark = Path.Combine(TestContext.TestRunDirectory!, Path.GetFileName(folder) + "-planted-ran");
        marks.Add(mark);
        foreach (string path in names.Select(name => Path.Combine(folder, name)))
        {
            File.WriteAllText(path, $"#!/bin/sh\necho \"$0\" >> '{mark}'\n");
            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            }
        }

        // The key only once the screen has settled, so that both programs stop at the same drawing.
        return new PtyScript().WaitForCount("5/5").Press("ctrl-t");
    }
    [TestMethod]
    public async Task TogglePreview_ShowsAHiddenPreview_MatchesFzf()
    {
        PtyScript script = new PtyScript().WaitForScreen(ShowsCountWithoutPreview, "5/5 and no preview")
            .Press("ctrl-t").WaitForEndedPreview(FirstPreview).WaitForCount("5/5").Press("esc");

        PtyResult fzf = await CompareAsync(HiddenPreview(), script);

        Assert.IsTrue(ShowsText(fzf.FinalFrame, FirstPreview));
    }

    [TestMethod]
    public async Task TogglePreview_HidesTheShownPreview_MatchesFzf()
    {
        PtyScript script = new PtyScript().WaitForScreen(ShowsCountWithoutPreview, "5/5 and no preview")
            .Press("ctrl-t").WaitForEndedPreview(FirstPreview)
            .Press("ctrl-t").WaitForScreen(ShowsCountWithoutPreview, "5/5 and no preview").Press("esc");

        PtyResult fzf = await CompareAsync(HiddenPreview(), script);

        Assert.IsFalse(ShowsText(fzf.FinalFrame, FirstPreview));
    }

    [TestMethod]
    [DataRow("ctrl-n", "row 2 ", "2/100")]
    [DataRow("ctrl-f", "row 23 ", "23/100")]
    public async Task PreviewScrollAction_MovesThePreview_MatchesFzf(string key, string firstRow, string offset)
    {
        FzfFinderCase finderCase = new("--preview=seq -f 'row %g ' 100", "--bind=ctrl-n:preview-down,ctrl-f:preview-page-down");
        PtyScript script = new PtyScript().WaitForCount("5/5").WaitForEndedPreview("1/100").Press(key).WaitForEndedPreview(offset).Press("esc");

        PtyResult fzf = await CompareAsync(finderCase, script);

        Assert.Contains(firstRow, fzf.FinalFrame.RowText(1));
    }

    [TestMethod]
    public async Task PreviewWindow_WrapsScrollsAndKeepsAHeader_MatchesFzf()
    {
        // 60 lines, each too long for the window: line 1 stays as the header.
        FzfFinderCase finderCase = new(
            "--preview=seq -f 'row %g of the preview, too long for one line of the window' 60",
            "--preview-window=wrap,+3/2,~1");
        PtyScript script = new PtyScript().WaitForCount("5/5").WaitForEndedPreview("/60").Press("esc");

        PtyResult fzf = await CompareAsync(finderCase, script);

        Assert.Contains("row 1 of the preview", fzf.FinalFrame.RowText(1));
        Assert.IsTrue(ShowsText(fzf.FinalFrame, "↳ "));
    }

    [TestMethod]
    public async Task Preview_ShowsItsColours_MatchesFzf()
    {
        // One line: a preview of more shows its position or not depending on how long its command runs (see the next test).
        const string Coloured = @"--preview=printf '\033[31mred\033[0m \033[1;38;5;45mbold\033[0m \033[4;48;2;16;32;48munder\033[0mline \033[7mreverse\033[0m end\n'";
        PtyScript script = new PtyScript().WaitForCount("5/5").WaitForEndedPreview("reverse end").Press("esc");

        PtyResult fzf = await CompareAsync(new FzfFinderCase(Coloured), script);

        (int row, int column) = FindText(fzf.FinalFrame, "bold");
        Assert.AreEqual(TerminalColour.FromAnsi(45), fzf.FinalFrame[row, column].Style.Foreground);
    }

    [TestMethod]
    public async Task ShortPreview_ThatOutlivesItsOutput_ShowsItsPosition_MatchesFzf()
    {
        // fzf 0.76.0 draws unchanged output again when the command ends and takes only its first line into account, so it
        // counts the rest as out of view. A command that ends at once shows no position.
        PtyScript ScriptIn(string folder) => new PtyScript().WaitForCount("5/5").WaitForText("two")
            .CreateFile(Path.Combine(folder, "may-end")).WaitForEndedPreview("1/2").Press("esc");
        FzfFinderCase finderCase = new(@"--preview=printf 'one\ntwo\n'; until [ -e may-end ]; do sleep 0.02; done");

        PtyResult fzf = await FzfFinderComparer.AssertMatchesFzfAsync(finderCase, ScriptIn, TestContext.CancellationToken);

        Assert.Contains(" 1/2 │", fzf.FinalFrame.RowText(1));
    }

    [TestMethod]
    public async Task SlowPreview_IsKilledWhenTheCursorMoves_MatchesFzf()
    {
        // The second preview speaks only once the process of the first is gone, long before its sleep ends.
        const string Slow = "--preview=if [ {} = src/main.rs ]; then echo $$ > slow; echo waiting; exec sleep 300; fi; "
            + "while kill -0 \"$(cat slow)\" 2> /dev/null; do sleep 0.02; done; echo killed before {}";
        PtyScript script = new PtyScript().WaitForCount("5/5").WaitForText("waiting")
            .Press("up").WaitForEndedPreview("killed before src/sub/lib.rs").WaitForCurrentLine("src/sub/lib.rs").Press("enter");

        AssertEnded(0, "src/sub/lib.rs\n", await CompareAsync(new FzfFinderCase(Slow), script));
    }

    [TestMethod]
    public async Task SelectAll_MarksEveryLine_MatchesFzf()
    {
        PtyScript script = new PtyScript().WaitForCount("5/5 (0)").Press("ctrl-a").WaitForCount("5/5 (5)").Press("enter");

        PtyResult fzf = await CompareAsync(new FzfFinderCase("-m", "--bind=ctrl-a:select-all"), script);

        AssertEnded(0, "src/main.rs\nsrc/sub/lib.rs\ndocs/readme.md\ndata.json\nMain.go\n", fzf);
    }

    [TestMethod]
    public async Task ChangeEvent_First_MovesToTheFirstLine_MatchesFzf()
    {
        // Without the binding the cursor stays on the second of the two matches, src/main.rs.
        PtyScript script = new PtyScript().WaitForCount("5/5").Press("up").WaitForCurrentLine("src/sub/lib.rs")
            .Type("main").WaitForText("> main").WaitForCount("2/5").WaitForMatchedCharacters(8).WaitForCurrentLine("Main.go").Press("enter");

        AssertEnded(0, "Main.go\n", await CompareAsync(new FzfFinderCase("--bind=change:first"), script));
    }

    [TestMethod]
    public async Task StartEvent_Reload_ReplacesTheCandidates_MatchesFzf()
    {
        PtyScript script = new PtyScript().WaitForCount("2/2").WaitForCurrentLine("reloaded one").Press("enter");

        PtyResult fzf = await CompareAsync(new FzfFinderCase(@"--bind=start:reload(printf 'reloaded one\nreloaded two\n')"), script);

        AssertEnded(0, "reloaded one\n", fzf);
    }

    [TestMethod]
    public async Task Execute_GivesTheTerminalToTheCommand_MatchesFzf()
    {
        // The prompt changes once the command has ended and the finder is back.
        FzfFinderCase finderCase = new("--bind=ctrl-e:execute(echo asked for {}; read -r answer; echo \"answer: $answer\")+change-prompt(executed> )");
        PtyScript script = new PtyScript().WaitForCount("5/5").Press("ctrl-e").WaitForText("asked for src/main.rs")
            .Type("yes\r").WaitForText("executed> ").WaitForCount("5/5").WaitForCurrentLine("src/main.rs").Press("enter");

        PtyResult fzf = await CompareAsync(finderCase, script);

        AssertEnded(0, "src/main.rs\n", fzf);
        Assert.IsTrue(ShowsText(fzf.PrimaryFrame, "answer: yes"));
    }

    [TestMethod]
    public async Task ExecuteSilent_RunsWithoutTheScreen_MatchesFzf()
    {
        // Enter prints what the silent command left in its file.
        FzfFinderCase finderCase = new("--bind=ctrl-e:execute-silent(echo unseen; echo silent {} > ran)+change-prompt(executed> ),enter:become(cat ran)");
        PtyScript script = new PtyScript().WaitForCount("5/5").Press("ctrl-e").WaitForText("executed> ").Press("enter");

        PtyResult fzf = await CompareAsync(finderCase, script);

        AssertEnded(0, "silent src/main.rs\n", fzf);
        Assert.IsFalse(ShowsText(fzf.PrimaryFrame, "unseen"));
    }

    [TestMethod]
    public async Task Become_EndsWithTheCommandsOutputAndExitCode_MatchesFzf()
    {
        PtyScript script = new PtyScript().WaitForCount("5/5").Press("enter");

        PtyResult fzf = await CompareAsync(new FzfFinderCase("--bind=enter:become(echo became {}; exit 7)"), script);

        AssertEnded(7, "became src/main.rs\n", fzf);
    }

    [TestMethod]
    [DataRow("transform-prompt(echo \"line {n} of $FZF_TOTAL_COUNT> \")", "line 0 of 5> ")]
    [DataRow("change-prompt(changed> )", "changed> ")]
    public async Task PromptAction_ReplacesThePrompt_MatchesFzf(string action, string prompt)
    {
        PtyScript script = new PtyScript().WaitForCount("5/5").Press("ctrl-t").WaitForText(prompt)
            .Type("json").WaitForText($"{prompt}json").WaitForCount("1/5").WaitForMatchedCharacters(4).Press("enter");

        AssertEnded(0, "data.json\n", await CompareAsync(new FzfFinderCase($"--bind=ctrl-t:{action}"), script));
    }

    [TestMethod]
    public async Task UnbindAndRebind_SwitchABindingOffAndOn_MatchesFzf()
    {
        // While its binding is off, the key types itself.
        PtyScript script = new PtyScript().WaitForCount("5/5").Type("z").WaitForText("> 1")
            .Press("ctrl-u").Type("z").WaitForText("> 1z")
            .Press("ctrl-r").Type("z").WaitForText("> 1z1").WaitForCount("0/5").Press("esc");

        PtyResult fzf = await CompareAsync(new FzfFinderCase("--bind=z:put(1),ctrl-u:unbind(z),ctrl-r:rebind(z)"), script);

        Assert.AreEqual("> 1z1", fzf.FinalFrame.RowText(23).TrimEnd());
    }

    [TestMethod]
    public async Task History_BringsBackTheQueryOfAnEarlierRun_MatchesFzf()
    {
        // Each program keeps its history in a folder of its own, which each of its two runs finds under the name "kept".
        // Each run adds its query, a repeated one too.
        DirectoryInfo fzfFolder = Directory.CreateTempSubdirectory("snip-conformance-history-");
        DirectoryInfo snipFolder = Directory.CreateTempSubdirectory("snip-conformance-history-");
        try
        {
            FzfFinderCase finderCase = new("--history=kept/history");
            PtyScript typing = new PtyScript().WaitForCount("5/5")
                .Type("main").WaitForText("> main").WaitForCount("2/5").WaitForMatchedCharacters(8).Press("enter");
            PtyScript recalling = new PtyScript().WaitForCount("5/5")
                .Press("ctrl-p").WaitForText("> main").WaitForCount("2/5").WaitForMatchedCharacters(8).Press("enter");

            AssertEnded(0, "Main.go\n", await CompareWithKeptFolderAsync(finderCase, typing, fzfFolder, snipFolder));
            AssertEnded(0, "Main.go\n", await CompareWithKeptFolderAsync(finderCase, recalling, fzfFolder, snipFolder));

            Assert.AreEqual("main\nmain\n", await ReadHistoryAsync(fzfFolder));
            Assert.AreEqual("main\nmain\n", await ReadHistoryAsync(snipFolder));
        }
        finally
        {
            fzfFolder.Delete(recursive: true);
            snipFolder.Delete(recursive: true);
        }
    }

    [TestMethod]
    public async Task Preview_SeesTheFzfVariables_MatchesFzf()
    {
        // Enter prints what the preview saw. The idle time depends on the machine's speed.
        FzfFinderCase finderCase = new(
            "-m",
            "--preview=env | grep -E '^(FZF_|LINES=|COLUMNS=)' | grep -v '^FZF_IDLE_TIME' | sort > seen; echo saw {}",
            "--bind=enter:become(cat seen)");
        PtyScript script = new PtyScript().WaitForCount("5/5 (0)").WaitForEndedPreview("saw src/main.rs")
            .Press("btab").WaitForCount("5/5 (1)").WaitForEndedPreview("saw src/sub/lib.rs").WaitForCurrentLine("src/sub/lib.rs").Press("enter");

        PtyResult fzf = await CompareAsync(finderCase, script);

        string[] seen = Encoding.UTF8.GetString(fzf.StandardOutput.Span).Split('\n');
        CollectionAssert.IsSubsetOf(
            new[] { "FZF_CURRENT_ITEM=src/sub/lib.rs", "FZF_KEY=shift-tab", "FZF_POS=2", "FZF_SELECT_COUNT=1", "FZF_TOTAL_COUNT=5" },
            seen);
    }

    /// <summary>The one expected difference, in <c>KnownDifferences.txt</c>: fzf opens a port and runs, snip refuses (ADR-0161).</summary>
    [TestMethod]
    [DataRow("--listen")]
    [DataRow("--listen-unsafe")]
    public async Task Listen_FzfRunsAndSnipRefusesWithExitCodeTwo(string option)
    {
        const string Refusal = "snip fuzzy does not support --listen or --listen-unsafe: snip never opens a network port";
        string fzfPath = FzfFinderComparer.RequireFzf();

        PtyResult fzf = await RunAloneAsync([fzfPath, option], new PtyScript().WaitForCount("5/5").Press("enter"));
        PtyResult snip = await RunAloneAsync([FzfFinderComparer.SnipExecutablePath, "fuzzy", option], new PtyScript());

        AssertEnded(0, "src/main.rs\n", fzf);
        AssertEnded(2, string.Empty, snip);
        Assert.AreEqual(Refusal + "\n", Encoding.UTF8.GetString(snip.TerminalOutput.Span));
    }

    private static FzfFinderCase HiddenPreview() =>
        new(EchoPreview, "--preview-window=hidden", "--bind=ctrl-t:toggle-preview");

    private static bool ShowsCountWithoutPreview(ScreenFrame frame) => ShowsText(frame, "  5/5 ─") && !ShowsText(frame, "preview of");

    private static bool ShowsText(ScreenFrame frame, string text) => FindText(frame, text).Row >= 0;

    // All text these cases look for is one cell a character, so a place in the row's text is a column.
    private static (int Row, int Column) FindText(ScreenFrame frame, string text)
    {
        for (int row = 0; row < frame.Size.Rows; row++)
        {
            int column = frame.RowText(row).IndexOf(text, StringComparison.Ordinal);
            if (column >= 0)
            {
                return (row, column);
            }
        }

        return (-1, -1);
    }

    // FzfScreenWaits.WaitForCurrentLine expects the list at the screen's left edge, where a preview may stand.
    private static PtyScript WaitForCurrentLineBesidePreview(PtyScript script, string candidate) => script.WaitForScreen(
        frame => Enumerable.Range(0, frame.Size.Rows).Any(row =>
            frame.RowText(row).IndexOf($"▌ {candidate} ", StringComparison.Ordinal) is >= 0 and int pointer
            && frame[row, pointer + 2].Style.Background == TerminalColour.FromAnsi(236)),
        $"'{candidate}' as the current line");

    private static void AssertEnded(int exitCode, string output, PtyResult result)
    {
        Assert.AreEqual(output, Encoding.UTF8.GetString(result.StandardOutput.Span));
        Assert.AreEqual(exitCode, result.ExitCode);
    }

    private Task<PtyResult> CompareAsync(FzfFinderCase finderCase, PtyScript script) =>
        FzfFinderComparer.AssertMatchesFzfAsync(finderCase, script, TestContext.CancellationToken);

    // The comparer asks for a script once for each program, fzf first, just before it starts it.
    private Task<PtyResult> CompareWithKeptFolderAsync(FzfFinderCase finderCase, PtyScript script, DirectoryInfo fzfFolder, DirectoryInfo snipFolder)
    {
        Queue<DirectoryInfo> keptFolders = new([fzfFolder, snipFolder]);
        return FzfFinderComparer.AssertMatchesFzfAsync(
            finderCase,
            folder =>
            {
                Directory.CreateSymbolicLink(Path.Combine(folder, "kept"), keptFolders.Dequeue().FullName);
                return script;
            },
            TestContext.CancellationToken);
    }

    private Task<string> ReadHistoryAsync(DirectoryInfo keptFolder) =>
        File.ReadAllTextAsync(Path.Combine(keptFolder.FullName, "history"), TestContext.CancellationToken);

    private Task<PtyResult> RunAloneAsync(string[] commandLine, PtyScript script)
    {
        FzfFinderCase finderCase = new();
        ProcessCommand command = new(commandLine[0], commandLine[1..], Path.GetTempPath()) { StandardInput = finderCase.Candidates };
        return new PtyDriver(finderCase.Size).RunAsync(command, script, TestContext.CancellationToken);
    }
}
