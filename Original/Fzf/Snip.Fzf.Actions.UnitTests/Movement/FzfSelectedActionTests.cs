using Snip.Fzf.Options.Typed.Sizes;

namespace Snip.Fzf.Actions.Movement;

/// <summary>
/// <c>prev-selected</c>, <c>next-selected</c> and their aliases <c>up-selected</c> and <c>down-selected</c> over
/// <c>seq 20</c> under <c>-m</c>, measured with fzf 0.76.0 (see <see cref="MovementHarness"/>; the cursor read with
/// <c>clear-selection+accept</c>).
/// </summary>
[TestClass]
public sealed class FzfSelectedActionTests
{
    [TestMethod]
    [DataRow("next-selected", "1")]
    [DataRow("down-selected", "1")]
    [DataRow("prev-selected", "4")]
    [DataRow("up-selected", "4")]
    public async Task Selected_FromTheThirdEntry_MovesToTheNearestMarkThatWay(string action, string cursorItem)
    {
        MovementHarness finder = await new MovementHarness(multi: int.MaxValue).Mark("1", "4").RunAsync("pos(3)", action);

        Assert.AreEqual(cursorItem, finder.CursorItem);
    }

    [TestMethod]
    public async Task NextSelected_FromTheFirstEntry_WrapsToTheTopOfTheList()
    {
        MovementHarness finder = await new MovementHarness(multi: int.MaxValue).Mark("3", "5").RunAsync("first", "next-selected");

        Assert.AreEqual("5", finder.CursorItem);
    }

    [TestMethod]
    public async Task NextSelected_InReverseLayout_MovesTowardsTheNextEntryAndWraps()
    {
        MovementHarness finder = await new MovementHarness(multi: int.MaxValue, settings: new() { Layout = FzfLayout.Reverse })
            .Mark("1", "5").RunAsync("pos(6)", "next-selected");

        Assert.AreEqual("1", finder.CursorItem);
    }

    [TestMethod]
    public async Task NextSelected_WithNothingMarked_Stays()
    {
        MovementHarness finder = await new MovementHarness(multi: int.MaxValue).RunAsync("up", "up", "next-selected");

        Assert.AreEqual("3", finder.CursorItem);
    }

    [TestMethod]
    [DataRow("next-selected")]
    [DataRow("prev-selected")]
    public async Task Selected_OnOneMarkedItem_StaysOnIt(string action)
    {
        MovementHarness finder = await new MovementHarness(count: 1, multi: int.MaxValue).Mark("1").RunAsync(action);

        Assert.AreEqual("1", finder.CursorItem);
    }

    [TestMethod]
    [DataRow("next-selected")]
    [DataRow("prev-selected")]
    public async Task Selected_OnAnEmptyList_LeavesTheCursorAtZero(string action)
    {
        MovementHarness finder = await new MovementHarness(count: 0, multi: int.MaxValue).RunAsync(action);

        Assert.AreEqual(0, finder.Selection.Cursor);
    }
}
