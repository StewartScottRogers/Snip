using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Render.Layout;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Actions.Mouse;

/// <summary>Clicks, double clicks and the wheel on the list and the query, each case measured as <see cref="MouseHarness"/> says.</summary>
[TestClass]
public sealed class FzfMouseHandlerTests
{
    [TestMethod]
    [DataRow("d:5:5 u:5:5", "", "4", DisplayName = "a click moves the cursor")]
    [DataRow("d:5:5 u:5:5", "--expect left-click", "4", DisplayName = "--expect left-click takes no click")]
    [DataRow("r:5:5 R:5:5", "--expect right-click -m", "4", DisplayName = "--expect right-click takes no click")]
    [DataRow("u:5:5", "", "1", DisplayName = "a release alone does nothing")]
    [DataRow("h:5:5", "", "1", DisplayName = "a sideways wheel turn does nothing")]
    [DataRow("d:5:2 u:5:2", "", "1", DisplayName = "a click on an empty line does nothing")]
    [DataRow("d:5:7 g:5:5 u:5:5", "", "4", DisplayName = "a drag moves the cursor along")]
    [DataRow("m:5:5 M:5:5", "-m", "4", DisplayName = "the middle button toggles as the right does")]
    [DataRow("r:5:5 R:5:5 r:5:6 R:5:6", "-m", "4|3", DisplayName = "the right button toggles")]
    [DataRow("c:5:5 C:5:5 c:5:6 C:5:6", "-m", "4|3", DisplayName = "ctrl-click toggles")]
    [DataRow("d:5:5 u:5:5", "--layout reverse", "3", DisplayName = "a click in the reverse layout")]
    [DataRow("d:5:3 u:5:3", "--layout reverse-list", "3", DisplayName = "a click in the reverse-list layout")]
    [DataRow("d:5:7 u:5:7", "--gap", "1", DisplayName = "a click on a gap goes to the first item")]
    [DataRow("d:5:6 u:5:6", "--gap", "2", DisplayName = "a click on an item between gaps")]
    [DataRow("w:5:5 w:5:5 W:5:5", "", "2", DisplayName = "the wheel moves the cursor")]
    [DataRow("w:5:10", "", "2", DisplayName = "the wheel works over the prompt too")]
    [DataRow("s:5:5 s:5:5", "-m", "1|2", DisplayName = "shift with the wheel toggles and moves")]
    [DataRow("d:5:5 u:5:5 d:5:5 u:5:5", "--no-mouse", "1", DisplayName = "--no-mouse ignores clicks")]
    [DataRow("w:5:5 r:5:5 R:5:5", "--no-mouse -m", "1", DisplayName = "--no-mouse ignores the wheel and right clicks")]
    public async Task HandleAsync_OnFiveItems_LeavesWhatEnterPrints(string script, string options, string accepted)
    {
        MouseHarness finder = new(5, options.Split(' ', StringSplitOptions.RemoveEmptyEntries));

        FzfDispatchOutcome outcome = await finder.PlayAsync(script);

        Assert.AreEqual(FzfDispatchOutcome.Completed, outcome);
        Assert.AreEqual(accepted, finder.Accepted);
    }

    [TestMethod]
    [DataRow("S:5:5", "1", "1|2")]
    [DataRow("d:5:5 u:5:5 S:5:5", "4", "3")]
    public async Task HandleAsync_ShiftWheelDown_TogglesThenMovesDown(string script, string marked, string notCursor)
    {
        MouseHarness finder = new(5, "-m");

        await finder.PlayAsync(script);

        Assert.AreEqual(marked, finder.Accepted);
        Assert.AreEqual(notCursor[0], finder.Selection.Current!.Item.OriginalText[0]);
    }

    [TestMethod]
    [DataRow("d:5:5 u:5:5 d:5:5 u:5:5", DisplayName = "the second release comes in time")]
    [DataRow("d:5:5 z:200 u:5:5 d:5:5 u:5:5", DisplayName = "the time runs from press to press")]
    [DataRow("d:5:5 u:5:5 d:5:5 z:379 u:5:5", DisplayName = "just inside the interval")]
    public async Task HandleAsync_DoubleClickInTime_AcceptsTheItem(string script)
    {
        MouseHarness finder = new(5);

        FzfDispatchOutcome outcome = await finder.PlayAsync(script);

        Assert.AreEqual(FzfDispatchOutcome.Stopped, outcome);
        Assert.AreEqual("4", finder.Finder.ExitRequest!.Items.Single().OriginalText);
    }

    [TestMethod]
    [DataRow("d:5:5 u:5:5 z:600 d:5:5 u:5:5", DisplayName = "the second press comes too late")]
    [DataRow("d:5:5 u:5:5 d:5:5 z:380 u:5:5", DisplayName = "the second release comes just too late")]
    [DataRow("d:5:5 u:5:5 d:6:5 u:6:5", DisplayName = "the pointer moved between")]
    [DataRow("r:5:5 R:5:5 r:5:5 R:5:5", DisplayName = "the right button")]
    [DataRow("d:5:5 u:5:5 r:5:5 R:5:5 d:5:5 u:5:5", DisplayName = "a right click between")]
    [DataRow("d:5:5 u:5:5 w:5:5 W:5:5", DisplayName = "the wheel")]
    public async Task HandleAsync_NotADoubleClick_DoesNotAccept(string script)
    {
        MouseHarness finder = new(5);

        FzfDispatchOutcome outcome = await finder.PlayAsync(script);

        Assert.AreEqual(FzfDispatchOutcome.Completed, outcome);
        Assert.IsNull(finder.Finder.ExitRequest);
        Assert.AreEqual("4", finder.Accepted);
    }

    [TestMethod]
    [DataRow("d:5:5 u:5:5 d:5:5 u:5:5 d:5:5 u:5:5", 1)]
    [DataRow("d:5:5 u:5:5 d:5:5 u:5:5 d:5:5 u:5:5 d:5:5 u:5:5", 2)]
    public async Task HandleAsync_MoreThanTwoClicks_StartsCountingAgain(string script, int doubleClicks)
    {
        MouseHarness finder = new(5, "--bind", "double-click:execute-silent(D)");

        await finder.PlayAsync(script);

        Assert.HasCount(doubleClicks, finder.Log);
    }

    [TestMethod]
    [DataRow("d:5:5 u:5:5 d:5:5 u:5:5", "4", DisplayName = "on an item")]
    [DataRow("d:5:1 u:5:1 d:5:1 u:5:1", "1", DisplayName = "on an empty line")]
    public async Task HandleAsync_ExpectedDoubleClick_IsTheExpectedKeyAnywhere(string script, string accepted)
    {
        MouseHarness finder = new(5, "--expect", "double-click");

        Assert.AreEqual(FzfDispatchOutcome.ExpectedKey, await finder.PlayAsync(script));

        Assert.AreEqual(accepted, finder.Accepted);
    }

    [TestMethod]
    public async Task HandleAsync_DoubleClickOnEmptyLineOrLastColumn_DoesNotAccept()
    {
        MouseHarness finder = new(5);

        Assert.AreEqual(FzfDispatchOutcome.Completed, await finder.PlayAsync("d:5:1 u:5:1 d:5:1 u:5:1 d:40:5 u:40:5 d:40:5 u:40:5"));

        Assert.AreEqual("1", finder.Accepted);
    }

    [TestMethod]
    public async Task HandleAsync_LeftClickBoundToAccept_AcceptsTheClickedItem()
    {
        MouseHarness finder = new(5, "--bind", "left-click:accept");

        Assert.AreEqual(FzfDispatchOutcome.Stopped, await finder.PlayAsync("d:5:5 u:5:5"));

        Assert.AreEqual("4", finder.Finder.ExitRequest!.Items.Single().OriginalText);
    }

    [TestMethod]
    public async Task HandleAsync_WheelBindingThatMarks_RaisesMultiEachTime()
    {
        MouseHarness finder = new(5, "-m", "--bind", "multi:execute-silent(M),scroll-up:toggle+up");

        await finder.PlayAsync("w:5:5 w:5:5");

        Assert.AreEqual("1|2", finder.Accepted);
        Assert.HasCount(2, finder.Log);
    }

    [TestMethod]
    [DataRow("d:5:1 u:5:1", "8", 3, DisplayName = "a click at the edge scrolls three lines on")]
    [DataRow("d:5:1 u:5:1 d:5:1 u:5:1", "14", 9, DisplayName = "so a double click there accepts an item further on")]
    public async Task HandleAsync_ClickWithinScrollOffOfTheEdge_ScrollsTheList(string script, string cursorItem, int offset)
    {
        MouseHarness finder = new(30);

        await finder.PlayAsync(script);

        Assert.AreEqual(cursorItem, finder.Accepted);
        Assert.AreEqual(offset, finder.Viewport.Offset);
    }

    [TestMethod]
    [DataRow(30, "d:40:3 u:40:3", "16", DisplayName = "a press on the bar")]
    [DataRow(30, "d:40:3 g:40:3", "19", DisplayName = "held still")]
    [DataRow(30, "d:40:3 g:1:20 u:1:20", "4", DisplayName = "dragged off the window's end")]
    [DataRow(5, "d:40:5 u:40:5", "1", DisplayName = "no bar when everything fits")]
    [DataRow(30, "d:40:9 u:40:9", "1", DisplayName = "the counter's line has no bar")]
    public async Task HandleAsync_PressOnTheListScrollBar_ScrollsTheList(int items, string script, string cursorItem)
    {
        MouseHarness finder = new(items);

        await finder.PlayAsync(script);

        Assert.AreEqual(cursorItem, finder.Accepted);
    }

    [TestMethod]
    [DataRow("d:60:3 u:60:3", 69)]
    [DataRow("d:60:3 g:60:12 u:60:12", 0)]
    public async Task HandleAsync_DragOfTheListScrollBar_ScrollsToThePointer(string script, int offset)
    {
        MouseHarness plain = new(new TerminalSize(60, 14), 100, string.Empty);

        await plain.PlayAsync(script);

        Assert.AreEqual(offset, plain.Viewport.Offset);
    }

    [TestMethod]
    [DataRow("d:5:10 u:5:10", "", 0, 2, DisplayName = "the prompt line")]
    [DataRow("d:1:10 u:1:10", "", 0, 0, DisplayName = "on the prompt itself")]
    [DataRow("d:5:10 u:5:10", "", 3, 5, DisplayName = "a query scrolled left")]
    [DataRow("d:30:10 u:30:10", "", 0, 6, DisplayName = "past the query")]
    [DataRow("d:5:9 u:5:9", "", 0, 6, DisplayName = "the counter's line")]
    [DataRow("d:5:1 u:5:1", "--layout reverse", 0, 2, DisplayName = "the reverse layout")]
    [DataRow("d:5:10 u:5:10", "--layout reverse-list", 0, 2, DisplayName = "the reverse-list layout")]
    [DataRow("d:7:9 u:7:9", "--input-border", 0, 2, DisplayName = "an input window")]
    [DataRow("d:7:8 u:7:8", "--input-border --info default", 0, 6, DisplayName = "the counter in an input window")]
    [DataRow("d:7:2 u:7:2", "--input-border --layout reverse", 0, 2, DisplayName = "an input window at the top")]
    [DataRow("d:5:10 u:5:10", "--no-input", 0, 6, DisplayName = "no input")]
    public async Task HandleAsync_ClickOnTheQuery_MovesItsCursor(string script, string options, int scroll, int cursor)
    {
        MouseHarness finder = new(new TerminalSize(40, 10), 5, "abcdef", options.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        finder.Finder.QueryScroll = scroll;

        await finder.PlayAsync(script);

        Assert.AreEqual(cursor, finder.Query.Editor.Cursor);
    }

    [TestMethod]
    public async Task HandleAsync_NothingMatches_WheelAndClicksDoNothing()
    {
        MouseHarness finder = new(0, "-m");

        Assert.AreEqual(FzfDispatchOutcome.Completed, await finder.PlayAsync("w:5:5 d:5:8 u:5:8 d:5:8 u:5:8"));

        Assert.AreEqual(string.Empty, finder.Accepted);
    }

    [TestMethod]
    public async Task HandleAsync_StaleScreenWithoutResults_DoubleClickDoesNotAccept()
    {
        FzfActionContext context = new();
        StaleScreen screen = new();
        context.Provide<IFzfMouseScreen>(screen);
        context.Provide(new Snip.Fzf.Session.Selection.FzfSelection(new Snip.Fzf.Session.Selection.FzfSelectionSettings()));
        context.Provide<IFzfDispatchState>(new FakeDispatchState());
        FzfActionRegistry registry = new();
        new FzfMouseActionGroup().Register(registry);
        _ = new FzfActionDispatcher(KeymapFixture.Build(), registry, context);
        FzfMouseHandler handler = new(context, isMouseEnabled: true, new ManualClock());

        foreach (bool isPressed in new[] { true, false, true, false })
        {
            FzfMouseEvent click = new(5, 5, FzfMouseButton.Left, isPressed, IsDoubleClick: false, FzfKeyModifiers.None);
            Assert.AreEqual(FzfDispatchOutcome.Completed, await handler.HandleAsync(click, CancellationToken.None));
        }
    }

    [TestMethod]
    public async Task Handler_RefusesMissingArguments()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfMouseHandler(null!, isMouseEnabled: true, TimeProvider.System));
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfMouseHandler(new FzfActionContext(), isMouseEnabled: true, null!));
        FzfMouseHandler handler = new(new FzfActionContext(), isMouseEnabled: true, TimeProvider.System);
        await Assert.ThrowsExactlyAsync<ArgumentNullException>(async () => await handler.HandleAsync(null!, CancellationToken.None));
    }

    /// <summary>A screen still showing an item that the results no longer hold.</summary>
    private sealed class StaleScreen : IFzfMouseScreen
    {
        public FzfScreenLayout Layout => FzfScreenLayout.Compute(new TerminalSize(40, 10), LayoutSettings);

        public FzfLayoutSettings LayoutSettings => FzfLayoutSettings.Default;

        public int SignColumns => 2;

        public int PromptColumns => 2;

        public int QueryScroll => 0;

        public int AverageItemLines => 1;

        public int? ItemPositionAt(int line) => 0;
    }
}
