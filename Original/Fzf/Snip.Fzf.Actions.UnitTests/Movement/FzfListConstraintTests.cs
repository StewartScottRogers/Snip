using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Actions.Movement;

/// <summary>
/// fzf 0.76.0's <c>constrain</c>: the cursor stays on the list and the offset shows it with <c>--scroll-off</c> lines
/// around it. The <c>--gap</c> cases were measured with fzf 0.76.0 (see <see cref="MovementHarness"/>); the multi-line
/// item cases follow the translation of <c>constrain</c>'s <c>add</c> closure.
/// </summary>
[TestClass]
public sealed class FzfListConstraintTests
{
    [TestMethod]
    public void Apply_WithAnOffsetPastTheList_BringsItBack()
    {
        MovementHarness finder = new(count: 5);
        finder.Viewport.Offset = 9;

        FzfListConstraint.Apply(finder.Selection, finder.Viewport, 3);

        Assert.AreEqual(0, finder.Viewport.Offset);
    }

    [TestMethod]
    public void Apply_WithAWindowOfNoLines_LeavesTheOffsetWithinTheList()
    {
        MovementHarness finder = new(maxItems: 0);
        finder.Viewport.Offset = 30;

        FzfListConstraint.Apply(finder.Selection, finder.Viewport, 3);

        Assert.AreEqual(20, finder.Viewport.Offset);
    }

    [TestMethod]
    public void Apply_WithACursorItemTallerThanTheWindow_ShowsItAlone()
    {
        MovementHarness finder = new();
        finder.Viewport.ExtraLines[5] = 20;
        finder.Selection.SetCursor(5);

        FzfListConstraint.Apply(finder.Selection, finder.Viewport, 0);

        Assert.AreEqual(5, finder.Viewport.Offset);
    }

    [TestMethod]
    public void Apply_WithATallItemAfterTheCursor_ScrollsPastItsFirstLines()
    {
        MovementHarness finder = new();
        finder.Viewport.ExtraLines[3] = 20;
        finder.Selection.SetCursor(3);

        FzfListConstraint.Apply(finder.Selection, finder.Viewport, 0);

        Assert.AreEqual(3, finder.Viewport.Offset);
    }

    [TestMethod]
    public void Apply_WithShortItemsBeforeTheOffset_FillsTheWindowFromThem()
    {
        MovementHarness finder = new(count: 5);
        finder.Viewport.ExtraLines[4] = 1;
        finder.Viewport.Offset = 4;
        finder.Selection.SetCursor(4);

        FzfListConstraint.Apply(finder.Selection, finder.Viewport, 3);

        Assert.AreEqual(0, finder.Viewport.Offset);
        Assert.AreEqual(4, finder.Selection.Cursor);
    }

    [TestMethod]
    public void Apply_WithMultiLineItemsAndScrollOff_CountsTheirLinesBeforeTheCursor()
    {
        MovementHarness finder = new();
        finder.Viewport.ExtraLines[8] = 2;
        finder.Viewport.ExtraLines[9] = 2;
        finder.Selection.SetCursor(10);

        FzfListConstraint.Apply(finder.Selection, finder.Viewport, 3);

        Assert.AreEqual(9, finder.Viewport.Offset);
    }

    [TestMethod]
    public void Apply_RefusesMissingArguments()
    {
        MovementHarness finder = new();

        Assert.ThrowsExactly<ArgumentNullException>(() => FzfListConstraint.Apply(null!, finder.Viewport, 3));
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfListConstraint.Apply(new FzfSelection(new FzfSelectionSettings()), null!, 3));
    }
}
