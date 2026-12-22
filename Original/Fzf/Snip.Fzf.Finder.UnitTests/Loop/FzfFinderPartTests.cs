using Snip.Fzf.Actions.Selection;
using Snip.Fzf.Options.Typed.Sizes;
using Snip.Fzf.Source.Commands;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Finder.Loop;

[TestClass]
public sealed class FzfFinderPartTests
{
    private static readonly FzfKeyEvent F5 = new(FzfKey.F5, FzfKeyModifiers.None, null, []);

    [TestMethod]
    public async Task RunAsync_APart_IsCalledForEventsRoundsPaintingAndTheEnd()
    {
        RecordingPart part = new();
        bool handled = false;
        part.OnF5 = _ =>
        {
            handled = true;
            return ValueTask.CompletedTask;
        };
        FinderRun run = FinderRun.With([part], ["one"], []);
        await run.Terminal.SeesAsync(screen => screen.Frame.RowText(0).EndsWith('P') && screen.Frame.ToString().Contains("1/1"));

        run.Press(F5, Keys.Enter);

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.IsTrue(handled);
        Assert.IsGreaterThan(0, part.Rounds);
        Assert.AreEqual(0, part.ExitCode);
    }

    [TestMethod]
    public async Task RunAsync_APartThatOverridesNothing_ChangesNothing()
    {
        FinderRun run = FinderRun.With([new EmptyPart()], ["one"], []);
        await run.SeesAsync("1/1");

        run.Press(F5, Keys.Enter);

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("one\n", run.Output);
    }

    [TestMethod]
    public void CreateParts_AnAssemblyThatNamesOne_CreatesIt()
    {
        IReadOnlyList<FzfFinderPart> parts = FzfFinderPartAttribute.CreateParts(typeof(RecordingPart).Assembly);

        Assert.IsInstanceOfType<RecordingPart>(parts.Single());
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task RunAsync_APartThatReloads_ShowsTheNewCandidates(bool keepsItems)
    {
        RecordingPart part = new();
        ScriptedCandidates second = new();
        part.OnF5 = _ =>
        {
            part.Session.Candidates.BeginReload(keepsItems);
            part.Session.Feed.SwitchTo(second);
            part.Session.Search.SearchAgain();
            return ValueTask.CompletedTask;
        };
        FinderRun run = FinderRun.With([part], ["one", "two"], []);
        await run.SeesAsync("2/2");

        run.Press(F5);
        await run.SeesAsync(keepsItems ? "2/2" : "0/0");
        second.Send(new FzfCandidateUpdate([ScriptedCandidates.RecordsOf("three")], ReplacesItems: true, EndsCommand: true, FailedCommand: "false"));

        await run.SeesAsync("1/1", "three");
        Assert.AreEqual("false", part.Session.Candidates.FailedCommand);
    }

    [TestMethod]
    public async Task RunAsync_ReplacedSource_SendsNothingMore()
    {
        RecordingPart part = new();
        ScriptedCandidates first = new ScriptedCandidates().Send("one");
        ScriptedCandidates second = new ScriptedCandidates().Send("two").End();
        part.OnF5 = _ =>
        {
            first.Send("late");
            part.Session.Candidates.BeginReload(keepsItems: false);
            part.Session.Feed.SwitchTo(second);
            return ValueTask.CompletedTask;
        };
        FinderRun run = FinderRun.With([part], first, []);
        await run.Clock.ElapseAsync(TimeSpan.FromMilliseconds(20));
        await run.SeesAsync("1/1", "one");

        run.Press(F5);

        await run.SeesAsync("1/1", "▌ two");
        Assert.IsTrue(first.Stopped.IsCancellationRequested);
        run.Press(Keys.Enter);
        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("two\n", run.Output);
    }

    [TestMethod]
    public async Task RunAsync_APartThatBorrowsTheTerminal_GivesItBack()
    {
        RecordingPart part = new();
        bool wasRaw = true;
        part.OnF5 = cancellationToken => part.Session.LendTerminalAsync(
            _ =>
            {
                wasRaw = part.Session.Screen.IsStarted;
                return ValueTask.CompletedTask;
            },
            cancellationToken);
        FinderRun run = FinderRun.With([part], ["one", "two"], []);
        await run.SeesAsync("2/2");

        run.Press(F5, Keys.Of('t'));

        await run.SeesAsync("1/2", "> t");
        Assert.IsFalse(wasRaw);
        run.Press(Keys.Enter);
        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("two\n", run.Output);
    }

    [TestMethod]
    public async Task RunAsync_APartThatEndsTheFinder_GivesItsExitCode()
    {
        RecordingPart part = new();
        part.OnF5 = _ =>
        {
            part.Session.Ending.RequestEnd(_ => ValueTask.FromResult(42));
            part.Session.Ending.RequestEnd(_ => ValueTask.FromResult(43));
            return ValueTask.CompletedTask;
        };
        FinderRun run = FinderRun.With([part], ["one"], []);
        await run.SeesAsync("1/1");

        run.Press(F5);

        Assert.AreEqual(42, await run.EndsAsync());
        Assert.AreEqual(string.Empty, run.Output);
        Assert.AreEqual(42, part.ExitCode);
    }

    [TestMethod]
    public async Task RunAsync_WhileTrackIsBlocked_TheListStaysAndTypingWaits()
    {
        RecordingPart part = new();
        part.OnF5 = _ =>
        {
            part.Session.Selection.BeginReload(sync: false);
            return ValueTask.CompletedTask;
        };
        FinderRun run = FinderRun.With([part], ["one", "two"], ["--track", "--id-nth=1", "--bind=focus:first"]);
        await run.SeesAsync("2/2");

        run.Press(F5);
        run.Terminal.Script.Enqueue(new FzfPasteEvent("t"));

        await run.Terminal.WhenReadAsync(2);
        await run.Terminal.SeesAsync(screen => !screen.IsCursorVisible);
        CollectionAssert.Contains(run.Rows(), "▌ one");
        part.Session.Query.UnblockTrack();
        Assert.IsFalse(part.Session.Query.IsTrackBlocked);
        run.Interrupt();
        Assert.AreEqual(130, await run.EndsAsync());
    }

    [TestMethod]
    [DataRow("--id-nth=1", "one")]
    [DataRow("--no-id-nth", "two")]
    public async Task RunAsync_ATrackedReload_WaitsForTheItemOnlyWithIdNth(string option, string current)
    {
        RecordingPart part = new();
        ScriptedCandidates second = new ScriptedCandidates().Send("two");
        part.OnF5 = _ =>
        {
            part.Session.Selection.BeginReload(sync: false);
            part.Session.Candidates.BeginReload(keepsItems: false);
            part.Session.Feed.SwitchTo(second);
            return ValueTask.CompletedTask;
        };
        FinderRun run = FinderRun.With([part], ["one"], ["--track", option, "--bind=focus:ignore"]);
        await run.SeesAsync("1/1", "one");

        run.Press(F5);
        await run.SeesAsync("⠋ 1/1 +T");
        second.Send("one").End();

        await run.SeesAsync("2/2");
        await run.SeesCurrentAsync(current);
    }

    [TestMethod]
    public async Task RunAsync_TrackCurrentThenAReloadToNothing_StopsTracking()
    {
        RecordingPart part = new();
        part.OnF5 = _ =>
        {
            part.Session.Candidates.BeginReload(keepsItems: false);
            part.Session.Feed.SwitchTo(new ScriptedCandidates().End());
            return ValueTask.CompletedTask;
        };
        FinderRun run = FinderRun.With([part], ["one"], ["--bind=ctrl-t:track-current"]);
        await run.SeesAsync("1/1");
        run.Press(Keys.Ctrl('t'));
        await run.SeesAsync("+t");

        run.Press(F5);

        await run.SeesAsync("  0/0 ─");
    }

    [TestMethod]
    public async Task Services_OfAStartedFinder_AnswerForItsState()
    {
        RecordingPart part = new();
        FinderRun run = FinderRun.With([part], ["one", "two"], ["--preview=x"]);
        await run.SeesAsync("2/2");
        FzfFinderSession session = part.Session;

        Assert.AreEqual(0, session.Screen.TopRow);
        Assert.AreEqual(new TerminalSize(40, 10), part.SizeWhenShown);
        Assert.AreEqual(FzfLayout.Default, session.Services.Get<IFzfListLayout>().Layout);
        Assert.IsTrue(session.Display.IsPreviewShown);
        session.Services.Get<IFzfPreviewWindowSwitch>().HidePreview();
        Assert.IsFalse(session.Display.IsPreviewShown);
        Assert.AreEqual("one", session.Query.CurrentItemText);
        Assert.AreEqual(1, session.Display.MeasureItem(0, 5).Lines);
        session.Query.RestoreQuery("back");
        Assert.AreEqual("back", session.Query.Query);
        long marks = session.Query.MarksVersion;
        session.Selection.ChangeMulti(5);
        session.Selection.SelectAll();
        Assert.AreEqual(marks + 1, session.Query.MarksVersion);
        Assert.AreEqual(marks + 1, session.Query.MarksVersion);
        FzfMatchedOnlyList list = new(session.Selection);
        Assert.IsFalse(list.IsRaw);
        Assert.AreEqual(0, list.BestMatch?.Index);
        Assert.IsTrue(list.IsMatch(1));
        Assert.IsFalse(list.IsMatch(7));
        session.Query.RequestQuit();
        run.Press(Keys.Of('x'));
        Assert.AreEqual(130, await run.EndsAsync());
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task RunAsync_ThatFails_StopsItsPartsOnce(bool failsToRestore)
    {
        RecordingPart part = new() { OnF5 = _ => throw new IOException("failed") };
        ObservedTerminal terminal = FinderRun.ScreenOf(40, 10);
        FinderRun run = FinderRun.With([part, new EmptyPart()], ["one"], [], terminal);
        await run.SeesAsync("1/1");
        terminal.WriteFailure = failsToRestore ? new IOException("gone") : null;

        run.Press(F5);

        await Assert.ThrowsExactlyAsync<IOException>(run.EndsAsync);
        Assert.AreEqual(1, part.Stops);
        Assert.IsNull(part.ExitCode);
    }

    [TestMethod]
    public async Task RunAsync_Interrupted_StopsItsParts()
    {
        RecordingPart part = new();
        FinderRun run = FinderRun.With([part], ["one"], []);
        await run.SeesAsync("1/1");

        run.Interrupt();

        Assert.AreEqual(130, await run.EndsAsync());
        Assert.AreEqual(1, part.Stops);
    }

    private sealed class EmptyPart : FzfFinderPart;
}
