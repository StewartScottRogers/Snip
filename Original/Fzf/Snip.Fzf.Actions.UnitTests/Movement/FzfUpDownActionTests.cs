using Snip.Fzf.Options.Typed.Sizes;

namespace Snip.Fzf.Actions.Movement;

/// <summary><c>up</c> and <c>down</c> over <c>seq 20</c> on eight list lines, measured with fzf 0.76.0 (see <see cref="MovementHarness"/>).</summary>
[TestClass]
public sealed class FzfUpDownActionTests
{
    [TestMethod]
    public async Task Up_ThreeTimes_MovesToTheFourthEntry()
    {
        MovementHarness finder = await new MovementHarness().RepeatAsync("up", 3);

        Assert.AreEqual("4", finder.CursorItem);
    }

    [TestMethod]
    public async Task Down_AtTheFirstEntry_Stays()
    {
        MovementHarness finder = await new MovementHarness().RunAsync("down");

        Assert.AreEqual("1", finder.CursorItem);
    }

    [TestMethod]
    public async Task Down_AtTheFirstEntryWithCycle_WrapsToTheLast()
    {
        MovementHarness finder = await new MovementHarness(settings: new() { Cycle = true }).RunAsync("down");

        Assert.AreEqual("20", finder.CursorItem);
        Assert.AreEqual("13", finder.OffsetItem);
    }

    [TestMethod]
    public async Task Up_AtTheLastEntryWithCycle_WrapsToTheFirst()
    {
        MovementHarness finder = await new MovementHarness(settings: new() { Cycle = true }).RunAsync("last", "up");

        Assert.AreEqual("1", finder.CursorItem);
        Assert.AreEqual(0, finder.Viewport.Offset);
    }

    [TestMethod]
    public async Task Up_AtTheLastEntryWithoutCycle_Stays()
    {
        MovementHarness finder = await new MovementHarness().RunAsync("last", "up");

        Assert.AreEqual("20", finder.CursorItem);
    }

    [TestMethod]
    [DataRow(FzfLayout.Reverse)]
    [DataRow(FzfLayout.ReverseList)]
    public async Task Down_InATopDownLayout_MovesToTheNextEntry(FzfLayout layout)
    {
        MovementHarness finder = await new MovementHarness(settings: new() { Layout = layout }).RunAsync("down");

        Assert.AreEqual("2", finder.CursorItem);
    }

    [TestMethod]
    public async Task Up_InReverseLayoutWithCycle_WrapsToTheLast()
    {
        MovementHarness finder = await new MovementHarness(settings: new() { Layout = FzfLayout.Reverse, Cycle = true }).RunAsync("up");

        Assert.AreEqual("20", finder.CursorItem);
    }

    [TestMethod]
    [DataRow(3, "6")]
    [DataRow(0, "3")]
    [DataRow(1, "4")]
    [DataRow(9, "7")]
    public async Task Up_NineTimes_ScrollsToKeepScrollOffLinesAboveTheCursor(int scrollOff, string offsetItem)
    {
        MovementHarness finder = await new MovementHarness(settings: new() { ScrollOff = scrollOff }).RepeatAsync("up", 9);

        Assert.AreEqual("10", finder.CursorItem);
        Assert.AreEqual(offsetItem, finder.OffsetItem);
    }

    [TestMethod]
    [DataRow("up")]
    [DataRow("down")]
    public async Task UpOrDown_OnAnEmptyList_LeavesTheCursorAtZero(string action)
    {
        MovementHarness finder = await new MovementHarness(count: 0, settings: new() { Cycle = true }).RunAsync(action);

        Assert.AreEqual(0, finder.Selection.Cursor);
        Assert.AreEqual(0, finder.Viewport.Offset);
        Assert.IsNull(finder.Selection.Current);
    }

    [TestMethod]
    [DataRow("up")]
    [DataRow("down")]
    public async Task UpOrDown_OnOneItemWithCycle_StaysOnIt(string action)
    {
        MovementHarness finder = await new MovementHarness(count: 1, settings: new() { Cycle = true }).RunAsync(action);

        Assert.AreEqual("1", finder.CursorItem);
    }
}
