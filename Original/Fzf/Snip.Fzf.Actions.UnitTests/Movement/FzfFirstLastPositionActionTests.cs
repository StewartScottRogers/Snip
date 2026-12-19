namespace Snip.Fzf.Actions.Movement;

/// <summary><c>first</c>, <c>top</c>, <c>last</c> and <c>pos(N)</c> over <c>seq 20</c> on eight list lines, measured with fzf 0.76.0 (see <see cref="MovementHarness"/>).</summary>
[TestClass]
public sealed class FzfFirstLastPositionActionTests
{
    [TestMethod]
    [DataRow(new[] { "last" }, "20", "13")]
    [DataRow(new[] { "up", "up", "up", "first" }, "1", "1")]
    [DataRow(new[] { "up", "up", "up", "top" }, "1", "1")]
    [DataRow(new[] { "pos(3)" }, "3", "1")]
    [DataRow(new[] { "pos(-2)" }, "19", "13")]
    [DataRow(new[] { "up", "up", "pos(0)" }, "1", "1")]
    [DataRow(new[] { "pos(25)" }, "20", "13")]
    [DataRow(new[] { "up", "up", "pos(-25)" }, "1", "1")]
    [DataRow(new[] { "up", "up", "pos(+4)" }, "4", "1")]
    [DataRow(new[] { "pos(99999999999)" }, "20", "13")]
    public async Task Jump_PutsTheCursorOnTheEntryAndScrollsToIt(string[] actions, string cursorItem, string offsetItem)
    {
        MovementHarness finder = await new MovementHarness().RunAsync(actions);

        Assert.AreEqual(cursorItem, finder.CursorItem);
        Assert.AreEqual(offsetItem, finder.OffsetItem);
    }

    [TestMethod]
    [DataRow("pos(x)")]
    [DataRow("pos( 1)")]
    [DataRow("pos")]
    public async Task Position_WithAnArgumentThatIsNoInteger_DoesNothing(string action)
    {
        MovementHarness finder = await new MovementHarness().RunAsync("up", "up", action);

        Assert.AreEqual("3", finder.CursorItem);
    }

    [TestMethod]
    [DataRow("first")]
    [DataRow("last")]
    [DataRow("pos(-1)")]
    [DataRow("pos(2)")]
    public async Task Jump_OnAnEmptyList_LeavesTheCursorAtZero(string action)
    {
        MovementHarness finder = await new MovementHarness(count: 0).RunAsync(action);

        Assert.AreEqual(0, finder.Selection.Cursor);
        Assert.AreEqual(0, finder.Viewport.Offset);
    }

    [TestMethod]
    [DataRow("last")]
    [DataRow("pos(-1)")]
    [DataRow("pos(5)")]
    public async Task Jump_OnOneItem_StaysOnIt(string action)
    {
        MovementHarness finder = await new MovementHarness(count: 1).RunAsync(action);

        Assert.AreEqual("1", finder.CursorItem);
    }

    [TestMethod]
    public async Task Last_WithGap_ScrollsSoTheLastEntryShows()
    {
        MovementHarness finder = await new MovementHarness(gap: 1).RunAsync("last");

        Assert.AreEqual("17", finder.OffsetItem);
    }

    [TestMethod]
    public async Task Last_WithAGapTallerThanTheWindow_ShowsTheLastEntryAlone()
    {
        MovementHarness finder = await new MovementHarness(gap: 9).RunAsync("last");

        Assert.AreEqual("20", finder.OffsetItem);
    }
}
