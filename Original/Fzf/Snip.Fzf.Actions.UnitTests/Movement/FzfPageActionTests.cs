using Snip.Fzf.Options.Typed.Sizes;

namespace Snip.Fzf.Actions.Movement;

/// <summary>
/// <c>page-up</c>, <c>page-down</c>, <c>half-page-up</c> and <c>half-page-down</c> over <c>seq 20</c> on eight list
/// lines, measured with fzf 0.76.0 (see <see cref="MovementHarness"/>); <c>--gap</c> puts the list in multi-line mode.
/// </summary>
[TestClass]
public sealed class FzfPageActionTests
{
    [TestMethod]
    [DataRow(new[] { "page-up" }, "8")]
    [DataRow(new[] { "page-up", "page-up" }, "15")]
    [DataRow(new[] { "half-page-up" }, "5")]
    [DataRow(new[] { "last", "page-down" }, "13")]
    [DataRow(new[] { "last", "half-page-down" }, "16")]
    public async Task Page_MovesAPageLessOneOrHalfAPage(string[] actions, string cursorItem)
    {
        MovementHarness finder = await new MovementHarness().RunAsync(actions);

        Assert.AreEqual(cursorItem, finder.CursorItem);
    }

    [TestMethod]
    [DataRow(new[] { "page-down" }, "8")]
    [DataRow(new[] { "last", "page-up" }, "13")]
    public async Task Page_InReverseLayout_TurnsAround(string[] actions, string cursorItem)
    {
        MovementHarness finder = await new MovementHarness(settings: new() { Layout = FzfLayout.Reverse }).RunAsync(actions);

        Assert.AreEqual(cursorItem, finder.CursorItem);
    }

    [TestMethod]
    [DataRow(3, "3")]
    [DataRow(1, "1")]
    public async Task PageUp_OnAShortList_StopsAtTheLastEntry(int count, string cursorItem)
    {
        MovementHarness finder = await new MovementHarness(count: count).RunAsync("page-up");

        Assert.AreEqual(cursorItem, finder.CursorItem);
    }

    [TestMethod]
    [DataRow("page-up")]
    [DataRow("half-page-down")]
    public async Task Page_OnAnEmptyList_LeavesTheCursorAtZero(string action)
    {
        MovementHarness finder = await new MovementHarness(count: 0).RunAsync(action);

        Assert.AreEqual(0, finder.Selection.Cursor);
    }

    [TestMethod]
    public async Task PageUp_InAOneLineWindow_MovesOneLine()
    {
        MovementHarness finder = await new MovementHarness(maxItems: 1).RunAsync("page-up", "half-page-up");

        Assert.AreEqual("3", finder.CursorItem);
    }

    [TestMethod]
    [DataRow(1, new[] { "page-up" }, "5", "4")]
    [DataRow(1, new[] { "page-up", "page-up" }, "8", "7")]
    [DataRow(1, new[] { "half-page-up" }, "5", "4")]
    [DataRow(1, new[] { "last", "page-down" }, "15", "14")]
    [DataRow(3, new[] { "page-up" }, "2", "2")]
    [DataRow(3, new[] { "page-up", "page-up" }, "3", "3")]
    [DataRow(3, new[] { "last", "page-down" }, "18", "18")]
    [DataRow(9, new[] { "page-up" }, "2", "2")]
    [DataRow(9, new[] { "last", "page-down" }, "19", "19")]
    [DataRow(2, new[] { "page-up" }, "3", "3")]
    [DataRow(2, new[] { "last", "page-down" }, "18", "18")]
    [DataRow(1, new[] { "pos(3)", "page-down" }, "1", "1")]
    [DataRow(1, new[] { "pos(19)", "page-up" }, "20", "17")]
    public async Task Page_WithGap_StopsBeforeSkippingAnEntry(int gap, string[] actions, string cursorItem, string offsetItem)
    {
        MovementHarness finder = await new MovementHarness(gap: gap).RunAsync(actions);

        Assert.AreEqual(cursorItem, finder.CursorItem);
        Assert.AreEqual(offsetItem, finder.OffsetItem);
    }

    [TestMethod]
    public async Task PageDown_WithGapOnAnEmptyList_LeavesTheCursorAtZero()
    {
        MovementHarness finder = await new MovementHarness(count: 0, gap: 1).RunAsync("page-down", "page-up");

        Assert.AreEqual(0, finder.Selection.Cursor);
    }
}
