using Snip.Fzf.Options.Typed.Sizes;

namespace Snip.Fzf.Actions.Selection;

// Measured with the pinned fzf 0.76.0 under script in WSL on 2026-12-18, input "a b c" (see AcceptActionTests). Under
// --layout=default the first entry is the bottom row, so tab's "down" cannot move from it.
[TestClass]
public sealed class ToggleMoveActionTests
{
    private const int Unlimited = int.MaxValue;

    [TestMethod]
    public async Task Tab_MarksAndMovesDown_WhichUnderTheDefaultLayoutStaysOnTheFirstEntry()
    {
        // fzf -m: Tab Tab Up Tab, Enter prints b.
        SelectionHarness harness = new("a|b|c", Unlimited);

        await harness.Press("tab");
        Assert.AreEqual("a", harness.Marks);
        Assert.AreEqual("a", harness.Current);

        await harness.Press("tab");
        await harness.Run("up");
        await harness.Press("tab");

        Assert.AreEqual("b", harness.Marks);
    }

    [TestMethod]
    public async Task Tab_UnderTheReverseLayout_MarksAndMovesToTheNextEntry()
    {
        // fzf -m --reverse: Tab Tab, Enter prints a b.
        SelectionHarness harness = new("a|b|c", Unlimited);
        harness.Finder.Layout = FzfLayout.Reverse;

        await harness.Press("tab");
        await harness.Press("tab");

        Assert.AreEqual("a|b", harness.Marks);
        Assert.AreEqual("c", harness.Current);
    }

    [TestMethod]
    public async Task Tab_WithoutMulti_NeitherMarksNorMoves()
    {
        // fzf: Tab, Enter prints a.
        SelectionHarness harness = new("a|b|c");
        harness.Finder.Layout = FzfLayout.Reverse;

        await harness.Press("tab");

        Assert.AreEqual(string.Empty, harness.Marks);
        Assert.AreEqual("a", harness.Current);
    }

    [TestMethod]
    public async Task ShiftTab_MarksAndMovesUp()
    {
        SelectionHarness harness = new("a|b|c", Unlimited);

        await harness.Press("shift-tab");

        Assert.AreEqual("a", harness.Marks);
        Assert.AreEqual("b", harness.Current);
    }

    [TestMethod]
    public async Task ShiftTab_PastTheMultiLimit_DoesNotMove()
    {
        SelectionHarness harness = new("a|b|c", multi: 1);

        await harness.Press("shift-tab");
        await harness.Press("shift-tab");

        Assert.AreEqual("a", harness.Marks);
        Assert.AreEqual("b", harness.Current);
    }

    [TestMethod]
    public async Task ToggleDown_TogglesThenMovesDown()
    {
        SelectionHarness harness = new("a|b|c", Unlimited);
        harness.Selection.SetCursor(2);

        await harness.Run("toggle-down");

        Assert.AreEqual("c", harness.Marks);
        Assert.AreEqual("b", harness.Current);
    }

    [TestMethod]
    public async Task ToggleDown_WithoutMulti_StillMoves()
    {
        // fzf expands toggle-down to toggle+down: down runs whether or not toggle marked anything.
        SelectionHarness harness = new("a|b|c");
        harness.Selection.SetCursor(2);

        await harness.Run("toggle-down");

        Assert.AreEqual(string.Empty, harness.Marks);
        Assert.AreEqual("b", harness.Current);
    }

    [TestMethod]
    public async Task ToggleUp_AtTheLastEntry_TogglesInPlace()
    {
        // fzf -m --bind ctrl-x:toggle-up: Up Up ctrl-x ctrl-x, Enter prints c.
        SelectionHarness harness = new("a|b|c", Unlimited, "--bind=ctrl-x:toggle-up");
        await harness.Run("up", "up");

        await harness.Press("ctrl-x");
        Assert.AreEqual("c", harness.Marks);

        await harness.Press("ctrl-x");
        Assert.AreEqual(string.Empty, harness.Marks);
        Assert.AreEqual("c", harness.Current);
    }

    [TestMethod]
    public async Task ToggleIn_UnderTheDefaultLayout_IsTab()
    {
        // fzf -m --bind ctrl-x:toggle-in: ctrl-x ctrl-x, Enter prints a.
        SelectionHarness harness = new("a|b|c", Unlimited);

        await harness.Run("toggle-in");

        Assert.AreEqual("a", harness.Marks);
        Assert.AreEqual("a", harness.Current);
    }

    [TestMethod]
    public async Task ToggleOut_UnderTheDefaultLayout_IsShiftTab()
    {
        // fzf -m --bind ctrl-x:toggle-out: ctrl-x ctrl-x, Enter prints a b.
        SelectionHarness harness = new("a|b|c", Unlimited);

        await harness.Run("toggle-out", "toggle-out");

        Assert.AreEqual("a|b", harness.Marks);
    }

    [TestMethod]
    [DataRow(FzfLayout.Reverse)]
    [DataRow(FzfLayout.ReverseList)]
    public async Task ToggleIn_UnderAReverseLayout_IsShiftTab(FzfLayout layout)
    {
        // fzf -m --reverse --bind ctrl-x:toggle-in: ctrl-x ctrl-x, Enter prints a.
        SelectionHarness harness = new("a|b|c", Unlimited);
        harness.Finder.Layout = layout;

        await harness.Run("toggle-in", "toggle-in");

        Assert.AreEqual(string.Empty, harness.Marks);
        Assert.AreEqual("a", harness.Current);
    }

    [TestMethod]
    public async Task ToggleOut_UnderAReverseLayout_IsTab()
    {
        SelectionHarness harness = new("a|b|c", Unlimited);
        harness.Finder.Layout = FzfLayout.Reverse;

        await harness.Run("toggle-out", "toggle-out");

        Assert.AreEqual("a|b", harness.Marks);
    }
}
