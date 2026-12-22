using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Process.Running;
using Snip.Fzf.Session.Selection;
using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Screen;

namespace Snip.Fzf.Finder.Preview;

/// <summary>The preview of a whole finder, with the texts fzf 0.76.0 showed for the same commands under tmux in WSL on 2026-12-21.</summary>
[TestClass]
public sealed class FzfPreviewPartTests
{
    private static readonly FzfKeyEvent Up = Keys.Up;

    [TestMethod]
    public async Task Preview_OfTheMeasuredOutput_DrawsTheFrameFzfDraws()
    {
        ScriptedProcessRunner commands = new ScriptedProcessRunner()
            .Respond(FzfProcessResult.Exited(0, FzfPreviewCapture.OutputFor("src/main.rs")))
            .Respond(FzfProcessResult.Exited(3, FzfPreviewCapture.OutputFor("src/lib.rs")));
        PreviewRun run = new(commands, "--preview=show {}");
        await run.SeesAsync("red src/main.rs", "4/4");

        run.Press(Up);
        await run.SeesAsync("red src/lib.rs");

        AssertSameFrame(FzfPreviewCapture.OutputAfterUp, run);
    }

    [TestMethod]
    public async Task Preview_OfASilentCommand_DrawsLoadingAsFzfDoes()
    {
        PreviewRun run = new(new ScriptedProcessRunner().RespondUntilCancelled(), "--preview=sleep 2");
        await run.SeesAsync("4/4");

        await run.Clock.ElapseAsync(PreviewRun.HalfASecond);
        await run.SeesAsync("Loading ..");

        AssertSameFrame(FzfPreviewCapture.Loading, run);
    }

    [TestMethod]
    public async Task Preview_Command_IsExpandedAndRunByTheShellWithTheWindowsSize()
    {
        ScriptedProcessRunner commands = new ScriptedProcessRunner().Respond(FzfProcessResult.Exited(0, "shown\n"));
        PreviewRun run = new(commands, "--preview=cat {} {q}", "--query=main");
        await run.SeesAsync("shown");

        FzfProcessRequest request = commands.Requests.Single();
        Assert.AreEqual("sh", request.CommandLine.Program);
        CollectionAssert.AreEqual(new[] { "-c", "cat 'src/main.rs' 'main'" }, request.CommandLine.Arguments.ToArray());
        Assert.IsTrue(request.CommandLine.NewProcessGroup);
        Assert.AreEqual(FzfInputMode.None, request.StandardInputMode);
        Assert.AreEqual(FzfOutputMode.MergeIntoStandardOutput, request.StandardError);
        Dictionary<string, string> environment = new(request.Environment);
        Assert.AreEqual("8", environment["FZF_PREVIEW_LINES"]);
        Assert.AreEqual("26", environment["FZF_PREVIEW_COLUMNS"]);
        Assert.AreEqual("8", environment["LINES"]);
        Assert.AreEqual("26", environment["COLUMNS"]);
        Assert.AreEqual("1", environment["FZF_PREVIEW_TOP"]);
        Assert.AreEqual("32", environment["FZF_PREVIEW_LEFT"]);
        Assert.AreEqual("main", environment["FZF_QUERY"]);
    }

    [TestMethod]
    public async Task Moving_WhileASilentCommandRuns_KillsItAfterHalfASecondAndRunsOnlyTheLast()
    {
        ScriptedProcessRunner commands = new ScriptedProcessRunner().RespondUntilCancelled().Respond(FzfProcessResult.Exited(0, "last\n"));
        PreviewRun run = new(commands, "--preview=show {}");
        await run.Clock.ElapseAsync(PreviewRun.Tick);

        run.Press(Up, Up, Up);
        await run.Terminal.WhenReadAsync(3);
        Assert.HasCount(1, commands.Requests);
        run.Clock.Advance(PreviewRun.HalfASecond);
        await run.SeesAsync("last");

        CollectionAssert.AreEqual(new[] { "show 'src/main.rs'", "show 'src/map.rs'" }, commands.Requests.Select(request => request.CommandLine.Arguments[^1]).ToArray());
    }

    [TestMethod]
    public async Task Moving_AwayFromACommandWithinItsGrace_LetsItEnd()
    {
        StagedCommands commands = new();
        PreviewRun run = new(commands, "--preview=show {}");
        StagedCommands.StagedCommand first = await commands.NextAsync();

        run.Press(Up);
        await run.Terminal.WhenReadAsync(1);
        first.Print("one\n");
        first.Exit();

        StagedCommands.StagedCommand second = await commands.NextAsync();
        Assert.IsFalse(await first.IsKilledAsync());
        Assert.AreEqual("show 'src/lib.rs'", second.Text);
    }

    [TestMethod]
    public async Task Output_OfACommandStillRunning_IsShownFromTheSecondTickAndKilledAtOnceOnMoving()
    {
        StagedCommands commands = new();
        PreviewRun run = new(commands, "--preview=show {}");
        StagedCommands.StagedCommand first = await commands.NextAsync();
        await PrintAsync(run, first, "one\npart");

        await TickAsync(run);
        await SettleAsync(run);
        Assert.AreEqual(string.Empty, run.PreviewRows()[0]);
        await TickAsync(run);
        await run.SeesAsync("one                      ⠋");
        await TickAsync(run);
        await run.SeesAsync("one                      ⠙");

        run.Press(Up);
        Assert.IsTrue(await first.IsKilledAsync());
        await run.SeesAsync("part");
        Assert.AreEqual("show 'src/lib.rs'", (await commands.NextAsync()).Text);
    }

    [TestMethod]
    public async Task Loading_AfterTheCommandsOwnOutput_IsNotShown()
    {
        StagedCommands commands = new();
        PreviewRun run = new(commands, "--preview=x");
        await PrintAsync(run, await commands.NextAsync(), "one\n");
        for (int tick = 0; tick < 4; tick++)
        {
            await TickAsync(run);
        }

        await run.SeesAsync("one                      ⠹");
        await TickAsync(run);

        await run.SeesAsync("one                      ⠸");
        await run.SeesNoAsync("Loading");
    }

    [TestMethod]
    public async Task Output_WithoutUnicode_SpinsInAscii()
    {
        StagedCommands commands = new();
        PreviewRun run = new(commands, "--preview=x", "--no-unicode");
        await PrintAsync(run, await commands.NextAsync(), "one\n");

        await TickAsync(run);
        await TickAsync(run);

        await run.SeesAsync("one                      -");
    }

    [TestMethod]
    public async Task Loading_AfterEarlierOutput_KeepsTheOldText()
    {
        ScriptedProcessRunner commands = new ScriptedProcessRunner().Respond(FzfProcessResult.Exited(0, "done src/main.rs\n")).RespondUntilCancelled();
        PreviewRun run = new(commands, "--preview=x {}");
        await run.SeesAsync("done src/main.rs");

        run.Press(Up);
        await run.Terminal.SeesAsync(_ => commands.Requests.Count == 2 || run.Terminal.Script.Writes.Count > 0);
        await run.Clock.ElapseAsync(PreviewRun.HalfASecond);

        await run.SeesAsync("done src/main.rsLoading ..");
    }

    [TestMethod]
    public async Task Output_ThatClearsTheScreenAndMovesDown_StartsAfresh()
    {
        StagedCommands commands = new();
        PreviewRun run = new(commands, "--preview=x");
        StagedCommands.StagedCommand command = await commands.NextAsync();

        command.Print("1\n2\n3\nx\u001b[2Jnew\nab\u001bDcd\u001b[1D\u001bDef\n");
        command.Exit();

        await run.SeesAsync("new", "ef");
        CollectionAssert.AreEqual(new[] { "new", "ab", "  cd", "   ef", "", "", "", "" }, run.PreviewRows());
    }

    [TestMethod]
    public async Task Output_ThatClearsTheScreenAfterItWasShown_GoesBackToTheTop()
    {
        StagedCommands commands = new();
        PreviewRun run = new(commands, "--preview=x", "--preview-window=+5");
        StagedCommands.StagedCommand command = await commands.NextAsync();
        await PrintAsync(run, command, Numbers(1, 20));
        await TickAsync(run);
        await TickAsync(run);
        await run.SeesAsync("5/20");

        command.Print("\u001b[2Jfresh\n");
        command.Exit();

        await run.SeesAsync("fresh");
        await run.SeesNoAsync("5/20");
    }

    [TestMethod]
    [DataRow("follow", "13/20", "33/40")]
    [DataRow("+10", "10/20", "10/40")]
    public async Task Window_WithFollowOrAnOffset_StartsWhereFzfDoes(string layout, string first, string last)
    {
        StagedCommands commands = new();
        PreviewRun run = new(commands, "--preview=x", "--preview-window=" + layout);
        StagedCommands.StagedCommand command = await commands.NextAsync();
        await PrintAsync(run, command, Numbers(1, 20));
        await TickAsync(run);
        await TickAsync(run);
        await run.SeesAsync("⠋ " + first);

        command.Print(Numbers(21, 20));
        command.Exit();

        await run.SeesAsync(last);
    }

    [TestMethod]
    public async Task Output_ShorterThanTheScrollOffset_IsNotShownBeforeTheEnd()
    {
        StagedCommands commands = new();
        PreviewRun run = new(commands, "--preview=x", "--preview-window=+10");
        StagedCommands.StagedCommand command = await commands.NextAsync();
        await PrintAsync(run, command, Numbers(1, 3));
        await TickAsync(run);
        await TickAsync(run);
        await SettleAsync(run);
        Assert.AreEqual(string.Empty, run.PreviewRows()[0]);

        command.Exit();

        await run.SeesAsync("3/3");
    }

    [TestMethod]
    public async Task ScrollActions_ChangeTheFirstLineShown()
    {
        PreviewRun run = new(Always(Numbers(1, 20)), "--preview=x", "--bind=a:preview-down,b:preview-page-down,c:preview-up,d:preview-top,e:preview-bottom");
        await run.SeesAsync("1/20");

        run.Press(Keys.Of('a'));
        await run.SeesAsync(" 2/20");
        run.Press(Keys.Of('b'));
        await run.SeesAsync("10/20");
        run.Press(Keys.Of('c'));
        await run.SeesAsync(" 9/20");
        run.Press(Keys.Of('e'));
        await run.SeesAsync("13/20");
        Assert.AreEqual("13", run.PreviewRows()[0][..2]);
        run.Press(Keys.Of('d'));
        await run.SeesAsync(" 1/20");
    }

    [TestMethod]
    public async Task ScrollActions_WhenAllTheTextIsShown_DoNothing()
    {
        PreviewRun run = new(Always("only\n"), "--preview=x", "--bind=a:preview-down");
        await run.SeesAsync("only");

        run.Press(Keys.Of('a'));
        await run.Terminal.WhenReadAsync(1);

        Assert.AreEqual("only", run.PreviewRows()[0]);
    }

    [TestMethod]
    public async Task TogglePreview_HidesTheWindowAndRunsTheCommandAgainWhenShown()
    {
        ScriptedProcessRunner commands = new ScriptedProcessRunner()
            .Respond(FzfProcessResult.Exited(0, "first\n"))
            .Respond(FzfProcessResult.Exited(0, "second\n"));
        PreviewRun run = new(commands, "--preview=x", "--bind=a:toggle-preview,b:toggle-preview-wrap");
        await run.SeesAsync("first");

        run.Press(Keys.Of('a'));
        await run.SeesNoAsync("╭");
        run.Press(Up);
        await run.Terminal.WhenReadAsync(2);
        Assert.HasCount(1, commands.Requests);
        run.Press(Keys.Of('a'));

        await run.SeesAsync("second", "╭");
        Assert.HasCount(2, commands.Requests);
    }

    [TestMethod]
    public async Task TogglePreview_WhileACommandRunsAndBackAgain_DoesNotShowTheForgottenText()
    {
        ScriptedProcessRunner commands = new ScriptedProcessRunner().Respond(FzfProcessResult.Exited(0, "first\n")).RespondUntilCancelled();
        PreviewRun run = new(commands, "--preview=x", "--bind=a:toggle-preview");
        await run.SeesAsync("first");
        run.Press(Keys.Of('a'));
        await run.SeesNoAsync("╭");

        run.Press(Keys.Of('a'));
        await run.SeesAsync("╭");
        await run.Clock.ElapseAsync(PreviewRun.HalfASecond);

        await run.SeesAsync("Loading ..");
        await run.SeesNoAsync("first");
    }

    [TestMethod]
    public async Task ChangePreview_RunsTheNewCommandAndKeepsTheOldTextUntilItPrints()
    {
        ScriptedProcessRunner commands = new ScriptedProcessRunner().Respond(FzfProcessResult.Exited(0, "old\n")).RespondUntilCancelled();
        PreviewRun run = new(commands, "--preview=x", "--bind=a:change-preview(new {})");
        await run.SeesAsync("old");

        run.Press(Keys.Of('a'));
        await run.Clock.ElapseAsync(PreviewRun.HalfASecond);

        await run.SeesAsync("old", "Loading ..");
        Assert.AreEqual("new 'src/main.rs'", commands.Requests[1].CommandLine.Arguments[^1]);
    }

    [TestMethod]
    public async Task ChangePreview_WithoutAPreview_ShowsTheWindow()
    {
        PreviewRun run = new(Always("text\n"), "--bind=a:change-preview(x),b:change-preview()");
        await run.SeesAsync("4/4");
        Assert.IsFalse(run.Session.Display.Layout.Preview is not null);

        run.Press(Keys.Of('a'));
        await run.SeesAsync("text", "╭");
        run.Press(Keys.Of('b'));

        await run.SeesNoAsync("╭");
    }

    [TestMethod]
    public async Task ChangePreviewWindow_MovesTheWindowAndKeepsTheText()
    {
        ScriptedProcessRunner commands = Always("text\n");
        PreviewRun run = new(commands, "--preview=x", "--bind=a:change-preview-window(up,3|hidden|),b:change-preview-window(up,<90(next,1,border-top))");
        await run.SeesAsync("text");

        run.Press(Keys.Of('a'));
        await run.Terminal.SeesAsync(screen => screen.Frame.RowText(1).StartsWith("│ text", StringComparison.Ordinal));
        Assert.HasCount(1, commands.Requests);
        run.Press(Keys.Of('a'));
        await run.SeesNoAsync("╭");
        run.Press(Keys.Of('a'));
        await run.SeesAsync("╭", "text");
        run.Press(Keys.Of('b'));

        await run.SeesNoAsync("╭");
        await run.SeesAsync("text");
    }

    [TestMethod]
    public async Task ChangePreviewWindow_ToOneWithoutTheBorderThatStoodInForTheSeparator_LaysOutAgain()
    {
        PreviewRun run = new(Always("text\n"), "--preview=x", "--info=hidden", "--preview-window=next,3,border-rounded", "--bind=a:change-preview-window(border-none)");
        await run.SeesAsync("text");
        int rowsBefore = run.Session.Display.Layout.InputLines;

        run.Press(Keys.Of('a'));

        await run.Terminal.SeesAsync(_ => run.Session.Display.Layout.InputLines != rowsBefore);
    }

    [TestMethod]
    public async Task PreviewAction_WithoutAPreview_ShowsItsOutputUntilTheCursorMoves()
    {
        ScriptedProcessRunner commands = new ScriptedProcessRunner()
            .Respond(FzfProcessResult.Exited(0, "usual\n"))
            .Respond(FzfProcessResult.Exited(0, "once\n"))
            .Respond(FzfProcessResult.Exited(0, "again\n"));
        PreviewRun run = new(commands, "--preview=x", "--bind=a:preview(echo once),b:refresh-preview");
        await run.SeesAsync("usual");

        run.Press(Keys.Of('a'));
        await run.SeesAsync("once");
        run.Press(Keys.Of('b'));

        await run.SeesAsync("again");
        Assert.AreEqual("echo once", commands.Requests[1].CommandLine.Arguments[^1]);
    }

    [TestMethod]
    public async Task PreviewAction_BoundToStart_ShowsItsWindow()
    {
        PreviewRun run = new(Always("begun\n"), "--bind=start:preview(x)");

        await run.SeesAsync("begun", "╭");
    }

    [TestMethod]
    public async Task Preview_WhenNothingMatches_IsEmptyUnlessTheCommandReadsTheQuery()
    {
        ScriptedProcessRunner commands = Always("item\n");
        PreviewRun run = new(commands, "--preview=x {}");
        await run.SeesAsync("item");

        run.Press(Keys.Of('z'));
        await run.SeesAsync("0/4");
        await run.SeesNoAsync("item");

        Assert.HasCount(1, commands.Requests);
    }

    [TestMethod]
    public async Task Preview_ThatReadsTheQuery_RunsOnceForEachQuery()
    {
        ScriptedProcessRunner commands = new ScriptedProcessRunner()
            .Respond(FzfProcessResult.Exited(0, "none\n"))
            .Respond(FzfProcessResult.Exited(0, "main\n"))
            .Respond(FzfProcessResult.Exited(0, "nothing\n"));
        PreviewRun run = new(commands, "--preview=x {q}");
        await run.SeesAsync("none");

        run.Press(Keys.Of('s'));
        await run.SeesAsync("main\n".TrimEnd(), "3/4");
        await run.SeesNoAsync("none");
        run.Press(Keys.Of('z'));
        await run.SeesAsync("nothing");

        CollectionAssert.AreEqual(new[] { "x ''", "x 's'", "x 'sz'" }, commands.Requests.Select(request => request.CommandLine.Arguments[^1]).ToArray());
    }

    [TestMethod]
    public async Task Marking_RunsTheCommandAgain()
    {
        ScriptedProcessRunner commands = new ScriptedProcessRunner().Respond(FzfProcessResult.Exited(0, "one\n")).Respond(FzfProcessResult.Exited(0, "two\n"));
        PreviewRun run = new(commands, "--multi", "--preview=x {+}", "--bind=a:toggle");
        await run.SeesAsync("one");

        run.Press(Keys.Of('a'));

        await run.SeesAsync("two");
    }

    [TestMethod]
    public async Task Preview_BeforeTheFirstCandidates_DoesNotRun()
    {
        StagedCommands commands = new();
        ScriptedCandidates candidates = new();
        PreviewRun run = new(commands, candidates, new TerminalSize(60, 10), isWindows: false, "--preview=date");
        await run.Clock.ElapseAsync(TimeSpan.FromMilliseconds(20));
        await run.SeesAsync("0/0");
        Assert.AreEqual(0, commands.Count);

        candidates.Send("one").End();

        await commands.NextAsync();
        await run.SeesAsync("1/1");
    }

    [TestMethod]
    public async Task Resizing_BringsTheWindowBackAndRunsItsCommand()
    {
        ScriptedProcessRunner commands = new ScriptedProcessRunner().Respond(FzfProcessResult.Exited(0, "text\n")).Respond(FzfProcessResult.Exited(0, "again\n"));
        PreviewRun run = new(commands, "--preview=x", "--preview-window=<28(hidden)");
        await run.SeesAsync("text");

        run.Terminal.Resize(new TerminalSize(50, 10));
        await run.Terminal.SeesAsync(screen => run.Session.Display is { Size.Columns: 50, Layout.Preview: null } && screen.Frame.ToString().Contains("4/4", StringComparison.Ordinal));
        run.Terminal.Resize(new TerminalSize(120, 12));

        await run.SeesAsync("again", "╭");
        Assert.HasCount(2, commands.Requests);
    }

    [TestMethod]
    public async Task Resizing_AWindowThatStays_RedrawsItsTextWithoutRunningAgain()
    {
        ScriptedProcessRunner commands = Always("text\n");
        PreviewRun run = new(commands, "--preview=x");
        await run.SeesAsync("text");

        run.Terminal.Resize(new TerminalSize(70, 12));

        await run.SeesAsync("text", "4/4");
        Assert.HasCount(1, commands.Requests);
    }

    [TestMethod]
    public async Task Window_WithoutSize_RunsTheCommandUnseen()
    {
        StagedCommands commands = new();
        PreviewRun run = new(commands, "--preview=x", "--preview-window=0");
        StagedCommands.StagedCommand command = await commands.NextAsync();
        await run.Clock.ElapseAsync(PreviewRun.HalfASecond);
        await PrintAsync(run, command, "text\n");
        command.Exit();
        Assert.IsFalse(await command.IsKilledAsync());
        await SettleAsync(run);

        Assert.IsFalse(run.Terminal.Read(screen => screen.Frame.ToString()).Contains("text", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task Preview_WhoseShellDoesNotStart_ShowsWhy()
    {
        ScriptedProcessRunner commands = new ScriptedProcessRunner().Respond(FzfProcessResult.NotStarted("No such file or directory"));
        PreviewRun run = new(commands, "--preview=x", "--with-shell=/nonexist -c", "--preview-window=up");

        await run.SeesAsync("fork/exec /nonexist: no such file or directory");
    }

    [TestMethod]
    public async Task Preview_WhoseRunnerFails_EndsTheFinder()
    {
        PreviewRun run = new(new FailingRunner(), "--preview=x");

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(run.EndsAsync);
    }

    [TestMethod]
    [DataRow("accept")]
    [DataRow("interrupt")]
    [DataRow("failure")]
    public async Task Ending_KillsTheCommandAndDeletesItsFiles(string ending)
    {
        StagedCommands commands = new();
        PreviewRun run = new(commands, "--preview={f}");
        StagedCommands.StagedCommand command = await commands.NextAsync();
        CollectionAssert.Contains(run.Files.Kept.ToArray(), command.Text);
        await run.SeesAsync("4/4");

        await EndAsync(run, ending);

        Assert.IsTrue(await command.IsKilledAsync());
        Assert.IsEmpty(run.Files.Kept);
        Assert.AreEqual(1, commands.Count);
    }

    [TestMethod]
    public async Task Ending_WhileAnotherCommandWaits_NeverRunsIt()
    {
        StagedCommands commands = new();
        PreviewRun run = new(commands, "--preview=x {}");
        StagedCommands.StagedCommand command = await commands.NextAsync();
        run.Press(Up);
        await run.Terminal.WhenReadAsync(1);

        run.Interrupt();
        Assert.AreEqual(130, await run.EndsAsync());

        Assert.IsTrue(await command.IsKilledAsync());
        Assert.AreEqual(1, commands.Count);
    }

    [TestMethod]
    public async Task Command_ThatHasEnded_DeletesItsFiles()
    {
        ScriptedProcessRunner commands = Always("text\n");
        PreviewRun run = new(commands, "--preview={f}");

        await run.SeesAsync("text");

        Assert.IsEmpty(run.Files.Kept);
        Assert.IsGreaterThan(0, run.Files.Written);
    }

    [TestMethod]
    public async Task ChangePreviewWindow_ThatMakesRoomForTheSeparator_DrawsIt()
    {
        PreviewRun run = new(Always("text\n"), "--preview=x", "--preview-window=next,3,border-rounded", "--bind=a:change-preview-window(border-none)");
        await run.SeesAsync("text", "4/4");
        await run.SeesNoAsync("4/4 ─");

        run.Press(Keys.Of('a'));

        await run.SeesAsync("text", "4/4 ─");
    }

    [TestMethod]
    public async Task ChangePreviewWindow_ThatChangesOnlyTheUnusedAlternative_DrawsTheSeparatorAgain()
    {
        PreviewRun run = new(Always("text\n"), "--preview=x", "--preview-window=next,3,border-rounded,<1(next,3,border-rounded)", "--bind=a:change-preview-window(<1(next,3,border-none))");
        await run.SeesAsync("text", "4/4");
        await run.SeesNoAsync("4/4 ─");

        run.Press(Keys.Of('a'));

        await run.SeesAsync("4/4 ─");
    }

    [TestMethod]
    public async Task Preview_WithWindowsRules_TakesASharpBorderAndTheWindowsShell()
    {
        ScriptedProcessRunner commands = Always("text\n");
        PreviewRun run = new(commands, isWindows: true, "--preview=x");

        await run.SeesAsync("text", "┌");

        StringAssert.Contains(commands.Requests[^1].CommandLine.ToString(), "cmd");
    }

    [TestMethod]
    public async Task Pane_GivenOtherSettings_DrawsThem()
    {
        PreviewRun run = new(Always("text\n"), "--preview=x");
        await run.SeesAsync("text");

        run.Session.Work.Post(_ =>
        {
            FzfPreviewPane pane = run.Session.Services.Get<FzfPreviewPane>();
            pane.Settings = pane.Settings with { Label = " mine " };
            return ValueTask.CompletedTask;
        });

        await run.SeesAsync("─ mine ─");
    }

    [TestMethod]
    public async Task Preview_WhileAReloadLooksForTheTrackedItem_WaitsForIt()
    {
        ScriptedProcessRunner commands = new ScriptedProcessRunner().Respond(FzfProcessResult.Exited(0, "text\n")).Respond(FzfProcessResult.Exited(0, "again\n"));
        PreviewRun run = new(commands, "--multi", "--track", "--id-nth=1", "--preview=x {+}");
        await run.SeesAsync("text");
        FzfSelection selection = run.Session.Selection;

        run.Session.Work.Post(token =>
        {
            selection.BeginReload(sync: false);
            selection.ToggleCurrent();
            return run.Session.Rounds.FinishAsync(token);
        });
        await SettleAsync(run);
        Assert.HasCount(1, commands.Requests);
        run.Session.Work.Post(token =>
        {
            selection.UnblockTrack();
            return run.Session.Rounds.FinishAsync(token);
        });

        await run.SeesAsync("again");
    }

    [TestMethod]
    public async Task Mouse_OverThePreview_ScrollsIt()
    {
        PreviewRun run = new(Always(Numbers(1, 20)), "--preview=x");
        await run.SeesAsync(" 1/20");
        FzfMouseEvent wheel = new(3, 40, FzfMouseButton.ScrollDown, true, false, FzfKeyModifiers.None);

        run.Terminal.Script.Enqueue(wheel);
        await run.SeesAsync(" 2/20");
        run.Terminal.Script.Enqueue(wheel with { Row = 5, Button = FzfMouseButton.Left }, wheel with { Row = 4, Button = FzfMouseButton.Left });

        await run.SeesAsync(" 3/20");
    }

    private static async Task EndAsync(PreviewRun run, string ending)
    {
        switch (ending)
        {
            case "accept":
                run.Press(Keys.Enter);
                Assert.AreEqual(0, await run.EndsAsync());
                break;
            case "interrupt":
                run.Interrupt();
                Assert.AreEqual(130, await run.EndsAsync());
                break;
            default:
                run.Session.Work.PostFailure(new IOException("failed"));
                await Assert.ThrowsExactlyAsync<IOException>(run.EndsAsync);
                break;
        }
    }

    private static ScriptedProcessRunner Always(string output) => new ScriptedProcessRunner()
        .Respond(FzfProcessResult.Exited(0, output))
        .Respond(FzfProcessResult.Exited(0, output))
        .Respond(FzfProcessResult.Exited(0, output));

    private static string Numbers(int first, int count) => string.Concat(Enumerable.Range(first, count).Select(number => $"{number}\n"));

    /// <summary>Has a command print whole lines and waits until the finder has taken them.</summary>
    private static async Task PrintAsync(PreviewRun run, StagedCommands.StagedCommand command, string text)
    {
        command.Print(text);
        await command.Pipe.WhenReadAsync(2);
        await SettleAsync(run);
    }

    /// <summary>Lets a tenth of a second pass and waits until the finder has drawn what it changed, so that two ticks are never taken as one.</summary>
    private static async Task TickAsync(PreviewRun run)
    {
        await run.Clock.ElapseAsync(PreviewRun.Tick);
        await SettleAsync(run);
    }

    /// <summary>Waits until the loop has run what is queued now, and has drawn.</summary>
    private static async Task SettleAsync(PreviewRun run)
    {
        for (int batch = 0; batch < 2; batch++)
        {
            TaskCompletionSource reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
            run.Session.Work.Post(_ =>
            {
                reached.SetResult();
                return ValueTask.CompletedTask;
            });
            await reached.Task.WaitAsync(FinderRun.Patience);
        }
    }

    private static void AssertSameFrame(ReadOnlySpan<byte> capture, PreviewRun run)
    {
        AnsiScreen fzf = new(new TerminalSize(60, 10));
        fzf.Write(capture);
        ScreenFrame drawn = run.Terminal.Read(screen => screen.AlternateFrame);
        for (int row = 0; row < drawn.Size.Rows; row++)
        {
            for (int column = 0; column < drawn.Size.Columns; column++)
            {
                Assert.AreEqual(fzf.AlternateFrame[row, column], drawn[row, column], $"row {row} column {column}\nfzf:\n{fzf.AlternateFrame}\nsnip:\n{drawn}");
            }
        }
    }

    private sealed class FailingRunner : IFzfProcessRunner
    {
        public Task<FzfProcessResult> RunAsync(FzfProcessRequest request, CancellationToken cancellationToken) => throw new InvalidOperationException("No runner.");
    }
}
