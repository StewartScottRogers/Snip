using Snip.Fzf.Options.Typed.Sizes;

namespace Snip.Fzf.Actions.Movement;

/// <summary><c>offset-up</c>, <c>offset-down</c> and <c>offset-middle</c> over <c>seq 20</c> on eight list lines, measured with fzf 0.76.0 (see <see cref="MovementHarness"/>).</summary>
[TestClass]
public sealed class FzfOffsetActionTests
{
    [TestMethod]
    [DataRow(3, 1, "2", "1")]
    [DataRow(0, 1, "2", "2")]
    [DataRow(3, 5, "6", "3")]
    [DataRow(0, 5, "6", "6")]
    public async Task OffsetUp_FromTheFirstEntry_MovesTheCursorWithTheList(int scrollOff, int times, string cursorItem, string offsetItem)
    {
        MovementHarness finder = await new MovementHarness(settings: new() { ScrollOff = scrollOff }).RepeatAsync("offset-up", times);

        Assert.AreEqual(cursorItem, finder.CursorItem);
        Assert.AreEqual(offsetItem, finder.OffsetItem);
    }

    [TestMethod]
    public async Task OffsetDown_AtTheStart_StaysAtTheFirstEntry()
    {
        MovementHarness finder = await new MovementHarness().RunAsync("offset-down");

        Assert.AreEqual("1", finder.CursorItem);
        Assert.AreEqual(0, finder.Viewport.Offset);
    }

    [TestMethod]
    public async Task OffsetDown_AfterNineUp_ScrollsAndMovesTheCursorDown()
    {
        MovementHarness finder = await (await new MovementHarness().RepeatAsync("up", 9)).RunAsync("offset-down");

        Assert.AreEqual("9", finder.CursorItem);
        Assert.AreEqual("5", finder.OffsetItem);
    }

    [TestMethod]
    public async Task OffsetDown_AfterTwelveUpWithoutScrollOff_KeepsTheCursorOnItsEntry()
    {
        MovementHarness finder = await (await new MovementHarness(settings: new() { ScrollOff = 0 }).RepeatAsync("up", 12)).RunAsync("offset-down");

        Assert.AreEqual("12", finder.CursorItem);
        Assert.AreEqual("5", finder.OffsetItem);
    }

    [TestMethod]
    public async Task OffsetUp_InReverseLayoutAtTheLast_ScrollsTheOtherWay()
    {
        MovementHarness finder = await new MovementHarness(settings: new() { Layout = FzfLayout.Reverse, ScrollOff = 0 }).RunAsync("last", "offset-up");

        Assert.AreEqual("19", finder.CursorItem);
        Assert.AreEqual("12", finder.OffsetItem);
    }

    [TestMethod]
    public async Task OffsetDown_InReverseLayoutAtTheStart_ScrollsTheOtherWay()
    {
        MovementHarness finder = await new MovementHarness(settings: new() { Layout = FzfLayout.Reverse, ScrollOff = 0 }).RunAsync("offset-down");

        Assert.AreEqual("2", finder.CursorItem);
        Assert.AreEqual("2", finder.OffsetItem);
    }

    [TestMethod]
    [DataRow(3)]
    [DataRow(0)]
    public async Task OffsetMiddle_AfterNineUp_CentresTheCursor(int scrollOff)
    {
        MovementHarness finder = await (await new MovementHarness(settings: new() { ScrollOff = scrollOff }).RepeatAsync("up", 9)).RunAsync("offset-middle");

        Assert.AreEqual("10", finder.CursorItem);
        Assert.AreEqual("7", finder.OffsetItem);
    }

    [TestMethod]
    [DataRow(3, "6")]
    [DataRow(0, "4")]
    public async Task Up_WithGap_KeepsScrollOffLines(int scrollOff, string offsetItem)
    {
        MovementHarness finder = await new MovementHarness(gap: 1, settings: new() { ScrollOff = scrollOff }).RepeatAsync("up", 6);

        Assert.AreEqual(offsetItem, finder.OffsetItem);
    }

    [TestMethod]
    public async Task OffsetUp_WithGapWithoutScrollOff_ScrollsWithTheCursor()
    {
        MovementHarness finder = await new MovementHarness(gap: 1, settings: new() { ScrollOff = 0 }).RepeatAsync("offset-up", 3);

        Assert.AreEqual("4", finder.CursorItem);
        Assert.AreEqual("4", finder.OffsetItem);
    }

    [TestMethod]
    public async Task OffsetMiddle_WithGapAfterSevenUp_CentresTheCursor()
    {
        MovementHarness finder = await (await new MovementHarness(gap: 1).RepeatAsync("up", 7)).RunAsync("offset-middle");

        Assert.AreEqual("7", finder.OffsetItem);
    }

    [TestMethod]
    [DataRow("offset-up")]
    [DataRow("offset-down")]
    [DataRow("offset-middle")]
    public async Task Offset_OnAnEmptyList_LeavesCursorAndOffsetAtZero(string action)
    {
        MovementHarness finder = await new MovementHarness(count: 0).RunAsync(action);

        Assert.AreEqual(0, finder.Selection.Cursor);
        Assert.AreEqual(0, finder.Viewport.Offset);
    }

    [TestMethod]
    [DataRow("offset-up")]
    [DataRow("offset-down")]
    public async Task Offset_OnOneItem_StaysOnIt(string action)
    {
        MovementHarness finder = await new MovementHarness(count: 1).RunAsync(action);

        Assert.AreEqual("1", finder.CursorItem);
        Assert.AreEqual(0, finder.Viewport.Offset);
    }
}
