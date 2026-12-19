namespace Snip.Fzf.Actions.Movement;

/// <summary>
/// <c>up-match</c>, <c>down-match</c> and <c>best</c> over <c>seq 20</c> on eight list lines, measured with fzf 0.76.0
/// (see <see cref="MovementHarness"/>): under <c>--raw</c> with the query <c>2</c>, the list holds every item and
/// <c>2</c>, <c>12</c> and <c>20</c> match.
/// </summary>
[TestClass]
public sealed class FzfMatchActionTests
{
    [TestMethod]
    [DataRow(new[] { "up-match" }, "2")]
    [DataRow(new[] { "up-match", "up-match" }, "12")]
    [DataRow(new[] { "up-match", "up-match", "up-match" }, "20")]
    [DataRow(new[] { "up-match", "up-match", "down-match" }, "2")]
    [DataRow(new[] { "up" }, "2")]
    [DataRow(new[] { "up", "up", "up", "up", "best" }, "2")]
    [DataRow(new[] { "up", "up", "up", "up", "first" }, "1")]
    [DataRow(new[] { "up-match", "up-match", "up-match", "up-match" }, "20")]
    [DataRow(new[] { "down-match" }, "1")]
    public async Task Match_InRawMode_MovesBetweenMatches(string[] actions, string cursorItem)
    {
        MovementHarness finder = Raw(new MovementHarness());

        await finder.RunAsync(actions);

        Assert.AreEqual(cursorItem, finder.CursorItem);
    }

    [TestMethod]
    public async Task UpMatch_InRawModeWithCycle_WrapsToTheFirstMatch()
    {
        MovementHarness finder = Raw(new MovementHarness(settings: new() { Cycle = true }));

        await finder.RunAsync("up-match", "up-match", "up-match", "up-match");

        Assert.AreEqual("2", finder.CursorItem);
    }

    [TestMethod]
    [DataRow(new[] { "up-match" }, "2")]
    [DataRow(new[] { "up", "up", "up", "best" }, "1")]
    public async Task Match_OutsideRawMode_MovesAsUpAndFirst(string[] actions, string cursorItem)
    {
        MovementHarness finder = await new MovementHarness().RunAsync(actions);

        Assert.AreEqual(cursorItem, finder.CursorItem);
    }

    [TestMethod]
    [DataRow("up-match")]
    [DataRow("best")]
    public async Task Match_InRawModeWithNoMatch_Stays(string action)
    {
        MovementHarness finder = new();
        finder.Raw.IsRaw = true;

        await finder.RunAsync("up", "up", action);

        Assert.AreEqual("3", finder.CursorItem);
    }

    [TestMethod]
    [DataRow("up-match")]
    [DataRow("down-match")]
    [DataRow("best")]
    public async Task Match_OnAnEmptyList_LeavesTheCursorAtZero(string action)
    {
        MovementHarness finder = Raw(new MovementHarness(count: 0));

        await finder.RunAsync(action);

        Assert.AreEqual(0, finder.Selection.Cursor);
    }

    [TestMethod]
    [DataRow("up-match")]
    [DataRow("down-match")]
    [DataRow("best")]
    public async Task Match_InRawModeOnOneItemWithCycle_StaysOnIt(string action)
    {
        MovementHarness finder = new(count: 1, settings: new() { Cycle = true });
        finder.Raw.IsRaw = true;
        finder.Raw.Query = "1";

        await finder.RunAsync(action);

        Assert.AreEqual("1", finder.CursorItem);
    }

    private static MovementHarness Raw(MovementHarness finder)
    {
        finder.Raw.IsRaw = true;
        finder.Raw.Query = "2";
        return finder;
    }
}
