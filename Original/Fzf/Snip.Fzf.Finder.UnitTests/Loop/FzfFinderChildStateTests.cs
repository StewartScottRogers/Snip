using Snip.Fzf.Actions.Mouse;
using Snip.Fzf.Actions.Transform;
using Snip.Fzf.Process.Running;
using Snip.Fzf.Process.Templates;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Finder.Loop;

/// <summary>What a command sees of the finder, measured on fzf 0.76.0 (WSL, pseudo-terminal, 2026-12-21) with <c>env</c> in <c>execute-silent</c>.</summary>
[TestClass]
public sealed class FzfFinderChildStateTests
{
    [TestMethod]
    public async Task ReadEnvironmentState_GivesTheMeasuredVariables()
    {
        RecordingPart part = new();
        FinderRun run = FinderRun.With([part], ["a", "b", "c"], ["-m", "--prompt=p> ", "--nth=1..2,..", "--with-nth=1..", "--header=hh", "--wrap"]);
        await run.SeesAsync("3/3");

        run.Press(Keys.Ctrl('k'), Keys.Tab);
        await run.Terminal.WhenReadAsync(2);

        Dictionary<string, string> variables = VariablesOf(part.Session);
        Assert.AreEqual("p> ", variables["FZF_PROMPT"]);
        Assert.AreEqual("..2,..", variables["FZF_NTH"]);
        Assert.AreEqual("1..", variables["FZF_WITH_NTH"]);
        Assert.AreEqual("toggle-down", variables["FZF_ACTION"]);
        Assert.AreEqual("tab", variables["FZF_KEY"]);
        Assert.AreEqual("▌", variables["FZF_POINTER"]);
        Assert.AreEqual("up", variables["FZF_DIRECTION"]);
        Assert.AreEqual("char", variables["FZF_WRAP"]);
        Assert.AreEqual("10", variables["FZF_LINES"]);
        Assert.AreEqual("40", variables["FZF_COLUMNS"]);
        Assert.AreEqual("3", variables["FZF_TOTAL_COUNT"]);
        Assert.AreEqual("3", variables["FZF_MATCH_COUNT"]);
        Assert.AreEqual("1", variables["FZF_SELECT_COUNT"]);
        Assert.AreEqual("1", variables["FZF_POS"]);
        Assert.AreEqual("a", variables["FZF_CURRENT_ITEM"]);
        Assert.IsFalse(variables.ContainsKey("FZF_PREVIEW_LINES"));
        Assert.IsFalse(variables.ContainsKey("FZF_CLICK_HEADER_WORD"));
    }

    [TestMethod]
    [DataRow("1", "1")]
    [DataRow("-1", "-1")]
    [DataRow("2..-1,..3", "2..,..3")]
    [DataRow("-1..", "-1")]
    public async Task ReadEnvironmentState_Nth_IsWrittenAsFzfWritesIt(string nth, string expected)
    {
        RecordingPart part = new();
        FinderRun run = FinderRun.With([part], ["a"], ["--nth=" + nth]);
        await run.SeesAsync("1/1");

        Assert.AreEqual(expected, VariablesOf(part.Session)["FZF_NTH"]);
    }

    [TestMethod]
    public async Task ReadEnvironmentState_AfterChangesAtRunTime_GivesTheSettingsAsTheyAre()
    {
        RecordingPart part = new();
        FinderRun run = FinderRun.With([part], ["a b"], ["--nth=1", "--with-nth=1..", "--preview-label=before"]);
        await run.SeesAsync("1/1");
        IFzfSettingsService settings = part.Session.Services.Get<IFzfSettingsService>();
        Assert.AreEqual("before", VariablesOf(part.Session)["FZF_PREVIEW_LABEL"]);

        (settings.Nth, settings.WithNth, settings.PreviewLabel) = ("2", "2..", "after");

        Dictionary<string, string> variables = VariablesOf(part.Session);
        Assert.AreEqual("2", variables["FZF_NTH"]);
        Assert.AreEqual("2..", variables["FZF_WITH_NTH"]);
        Assert.AreEqual("after", variables["FZF_PREVIEW_LABEL"]);
    }

    [TestMethod]
    public async Task ReadEnvironmentState_WithNothingListed_HasNoCurrentItem()
    {
        RecordingPart part = new();
        FinderRun run = FinderRun.With([part], [], ["--margin=1", "--raw", "--preview=x", "--preview-window=up,3,border-none"]);
        await run.SeesAsync("0/0");
        run.Clock.Advance(TimeSpan.FromSeconds(2));

        Dictionary<string, string> variables = VariablesOf(part.Session);

        Assert.AreEqual(string.Empty, variables["FZF_KEY"]);
        Assert.AreEqual("0", variables["FZF_RAW"]);
        Assert.AreEqual("0", variables["FZF_POS"]);
        Assert.AreEqual("2000", variables["FZF_IDLE_TIME_MS"]);
        Assert.AreEqual("8", variables["FZF_LINES"]);
        Assert.AreEqual("38", variables["FZF_COLUMNS"]);
        Assert.AreEqual("3", variables["FZF_PREVIEW_LINES"]);
        Assert.AreEqual("1", variables["FZF_PREVIEW_TOP"]);
        Assert.IsFalse(variables.ContainsKey("FZF_CURRENT_ITEM"));
        Assert.IsNull(part.Session.Services.Get<IFzfPlaceholderState>().CurrentItem);
    }

    [TestMethod]
    public async Task ReadEnvironmentState_InlineWithoutAReplyFromTheTerminal_CountsThePreviewFromTheTop()
    {
        RecordingPart part = new();
        FinderRun run = FinderRun.With([part], ["a"], ["--height=6", "--preview=x", "--preview-window=up,2,border-none"]);
        await run.Clock.ElapseAsync(TimeSpan.FromMilliseconds(500));
        await run.SeesAsync("1/1");

        Assert.AreEqual("0", VariablesOf(part.Session)["FZF_PREVIEW_TOP"]);
    }

    [TestMethod]
    public async Task ReadEnvironmentState_AfterClicks_GivesTheWordsClicked()
    {
        RecordingPart part = new();
        FinderRun run = FinderRun.With([part], ["name size", "a"], ["--header=foo bar", "--header-lines=1", "--footer=one two"]);
        await run.SeesAsync("1/1");
        FzfSectionClicks clicks = part.Session.Services.Get<FzfSectionClicks>();
        clicks.ClickHeader(1, 6);
        clicks.ClickFooter(1, 1);

        Dictionary<string, string> variables = VariablesOf(part.Session);

        Assert.AreEqual("size", variables["FZF_CLICK_HEADER_WORD"]);
        Assert.AreEqual("2", variables["FZF_CLICK_HEADER_NTH"]);
        Assert.AreEqual("one", variables["FZF_CLICK_FOOTER_WORD"]);
    }

    [TestMethod]
    [DataRow(null, "'b c'")]
    [DataRow(" ", "'b'")]
    [DataRow("[ ,]+", "'b'")]
    public async Task Expander_FollowsTheDelimiter(string? delimiter, string expected)
    {
        RecordingPart part = new();
        string[] arguments = delimiter is null ? ["--ansi", "--delimiter=a "] : ["--delimiter=" + delimiter];
        FinderRun run = FinderRun.With([part], ["\u001b[1ma b c"], arguments);
        await run.SeesAsync("1/1");
        FzfFinderSession session = part.Session;

        using FzfExpandedCommand command = session.Services.Get<FzfPlaceholderExpander>().Expand("{2}", false, session.Services.Get<IFzfPlaceholderState>());

        Assert.AreEqual(expected, command.Command);
    }

    [TestMethod]
    public async Task Expander_UnderAnsi_LeavesOutALinkWithACharacterOutsideAscii()
    {
        RecordingPart part = new();
        FinderRun run = FinderRun.With([part], ["b\u001b]8;;é\u0007c"], ["--ansi"]);
        await run.SeesAsync("1/1");
        FzfFinderSession session = part.Session;

        using FzfExpandedCommand command = session.Services.Get<FzfPlaceholderExpander>().Expand("{}", false, session.Services.Get<IFzfPlaceholderState>());

        Assert.AreEqual("'bc'", command.Command);
    }

    [TestMethod]
    [DataRow("a,b", "\n")]
    [DataRow("a,b", "\0")]
    public async Task Expander_WritesTheItemsOfAFileWithThePrintSeparator(string records, string separator)
    {
        RecordingPart part = new();
        FinderRun run = FinderRun.With([part], records.Split(','), ["-m", "--bind=start:pos(2)", separator == "\0" ? "--print0" : "--no-print0"]);
        await run.SeesAsync("2/2");
        FzfFinderSession session = part.Session;
        session.Selection.SelectAll();

        using FzfExpandedCommand command = session.Services.Get<FzfPlaceholderExpander>().Expand("{+f} {*n} {q} {fzf:prompt} {fzf:action}", false, session.Services.Get<IFzfPlaceholderState>());

        StringAssert.EndsWith(command.Command, " 0 1 '' '> ' position");
        Assert.AreEqual($"a{separator}b{separator}", run.TemporaryFiles.TextOf(command.TemporaryFiles.Single()));
    }

    [TestMethod]
    public void Note_NamesWhatTheUserDid()
    {
        ManualClock clock = new();
        FzfFinderActivity activity = new(clock, isWindows: false);

        Assert.AreEqual("ctrl-t", KeyAfter(activity, Keys.Ctrl('t')));
        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.AreEqual("ctrl-t", KeyAfter(activity, new FzfResizeEvent(new TerminalSize(1, 1))));
        Assert.AreEqual(TimeSpan.FromSeconds(1), activity.IdleTime);
        Assert.AreEqual("space", KeyAfter(activity, new FzfPasteEvent("x ")));
        Assert.AreEqual(TimeSpan.Zero, activity.IdleTime);
        Assert.AreEqual("space", KeyAfter(activity, new FzfPasteEvent(string.Empty)));
        Assert.AreEqual(string.Empty, KeyAfter(activity, Mouse(FzfMouseButton.Left, isPressed: true)));
        Assert.AreEqual("click", KeyAfter(activity, Mouse(FzfMouseButton.Left, isPressed: false)));
        Assert.AreEqual("ctrl-alt-shift-right-click", KeyAfter(activity, Mouse(FzfMouseButton.Right, isPressed: false, FzfKeyModifiers.Ctrl | FzfKeyModifiers.Alt | FzfKeyModifiers.Shift)));
        Assert.AreEqual("right-click", KeyAfter(activity, Mouse(FzfMouseButton.ScrollUp, isPressed: true)));
        Assert.AreEqual("right-click", KeyAfter(activity, Mouse(FzfMouseButton.ScrollDown, isPressed: true)));
    }

    private static Dictionary<string, string> VariablesOf(FzfFinderSession session) =>
        new(FzfChildEnvironment.For(session.Services.Get<IFzfChildEnvironmentSource>().ReadEnvironmentState(), forPreview: false));

    private static FzfMouseEvent Mouse(FzfMouseButton button, bool isPressed, FzfKeyModifiers modifiers = FzfKeyModifiers.None) => new(0, 0, button, isPressed, false, modifiers);

    private static string KeyAfter(FzfFinderActivity activity, FzfTerminalEvent terminalEvent)
    {
        activity.Note(terminalEvent);
        return activity.Key;
    }
}
