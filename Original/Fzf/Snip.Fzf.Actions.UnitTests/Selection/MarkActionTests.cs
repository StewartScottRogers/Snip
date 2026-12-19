using Snip.Fzf.Actions.Registry;

namespace Snip.Fzf.Actions.Selection;

// Measured with the pinned fzf 0.76.0 under script in WSL on 2026-12-18, input "a b c" (see AcceptActionTests); the
// marks are read from what Enter prints. Past the -m limit a mark does nothing and fzf shows no message: the info line
// reads "3/3 (2/2)".
[TestClass]
public sealed class MarkActionTests
{
    private const int Unlimited = int.MaxValue;

    [TestMethod]
    public async Task Toggle_WithoutMulti_MarksNothing()
    {
        // fzf --bind ctrl-x:toggle: ctrl-x, Enter prints a.
        SelectionHarness harness = new("a|b|c");

        Assert.AreEqual(FzfActionResult.Continue, await harness.Run("toggle"));

        Assert.AreEqual(string.Empty, harness.Marks);
    }

    [TestMethod]
    public async Task Toggle_MarksThenUnmarks_TheItemUnderTheCursor_WhichStays()
    {
        SelectionHarness harness = new("a|b|c", Unlimited);

        await harness.Run("toggle");
        Assert.AreEqual("a", harness.Marks);
        Assert.AreEqual("a", harness.Current);

        await harness.Run("toggle");
        Assert.AreEqual(string.Empty, harness.Marks);
    }

    [TestMethod]
    public async Task Toggle_PastTheMultiLimit_DoesNothing()
    {
        // fzf -m2 --bind tab:toggle: Tab Up Tab Up Tab, Enter prints a b.
        SelectionHarness harness = new("a|b|c", multi: 2);

        await harness.Run("toggle", "up", "toggle", "up", "toggle");

        Assert.AreEqual("a|b", harness.Marks);
        Assert.AreEqual("c", harness.Current);
    }

    [TestMethod]
    public async Task Toggle_OnAnEmptyList_DoesNothing()
    {
        SelectionHarness harness = new("a|b|c", Unlimited);
        harness.Show(string.Empty);

        await harness.Run("toggle");

        Assert.AreEqual(string.Empty, harness.Marks);
    }

    [TestMethod]
    public async Task Select_Twice_MarksOnce()
    {
        // fzf -m --bind ctrl-x:select: ctrl-x ctrl-x, Enter prints a.
        SelectionHarness harness = new("a|b|c", Unlimited);

        await harness.Run("select", "select");

        Assert.AreEqual("a", harness.Marks);
    }

    [TestMethod]
    public async Task Select_WithoutMultiOrPastTheLimit_MarksNothing()
    {
        SelectionHarness single = new("a|b|c");
        SelectionHarness limited = new("a|b|c", multi: 1);

        await single.Run("select");
        await limited.Run("select", "up", "select");

        Assert.AreEqual(string.Empty, single.Marks);
        Assert.AreEqual("a", limited.Marks);
    }

    [TestMethod]
    public async Task Select_OnAnEmptyList_DoesNothing()
    {
        SelectionHarness harness = new("a|b|c", Unlimited);
        harness.Show(string.Empty);

        await harness.Run("select");

        Assert.AreEqual(string.Empty, harness.Marks);
    }

    [TestMethod]
    public async Task Deselect_UnmarksTheItemUnderTheCursorOnly()
    {
        SelectionHarness harness = new("a|b|c", Unlimited);
        await harness.Run("select", "up", "select");

        await harness.Run("deselect", "deselect");

        Assert.AreEqual("a", harness.Marks);
    }

    [TestMethod]
    public async Task Deselect_OnAnEmptyList_DoesNothing()
    {
        SelectionHarness harness = new("a|b|c", Unlimited);
        await harness.Run("select");
        harness.Show(string.Empty);

        await harness.Run("deselect");

        Assert.AreEqual("a", harness.Marks);
    }

    [TestMethod]
    public async Task SelectAll_MarksTheMatchesInListOrder()
    {
        // fzf -m --bind ctrl-x:select-all: ctrl-x, Enter prints a b c.
        SelectionHarness harness = new("a|b|c", Unlimited);

        await harness.Run("select-all");

        Assert.AreEqual("a|b|c", harness.Marks);
    }

    [TestMethod]
    public async Task SelectAll_StopsAtTheMultiLimit()
    {
        // fzf -m2 --bind ctrl-x:select-all: ctrl-x, Enter prints a b.
        SelectionHarness harness = new("a|b|c", multi: 2);

        await harness.Run("select-all");

        Assert.AreEqual("a|b", harness.Marks);
    }

    [TestMethod]
    public async Task SelectAll_MarksOnlyTheMatches()
    {
        // fzf -m --bind ctrl-x:select-all: "b", ctrl-x, ctrl-u, Enter prints b.
        SelectionHarness harness = new("a|b|c", Unlimited);
        harness.Show("b");

        await harness.Run("select-all");
        harness.Show("a|b|c");

        Assert.AreEqual("b", harness.Marks);
    }

    [TestMethod]
    public async Task DeselectAll_UnmarksOnlyTheMatches()
    {
        // fzf -m --bind ctrl-a:select-all,ctrl-b:deselect-all: ctrl-a, "b", ctrl-b, ctrl-u, Enter prints a c.
        SelectionHarness harness = new("a|b|c", Unlimited);
        await harness.Run("select-all");
        harness.Show("b");

        await harness.Run("deselect-all");

        Assert.AreEqual("a|c", harness.Marks);
    }

    [TestMethod]
    public async Task ToggleAll_UnmarksTheMarkedAndMarksTheRest()
    {
        // fzf -m --bind ctrl-x:toggle-all: Tab, ctrl-x, Enter prints b c; the same under -m2.
        SelectionHarness unlimited = new("a|b|c", Unlimited);
        SelectionHarness limited = new("a|b|c", multi: 2);

        await unlimited.Run("toggle", "toggle-all");
        await limited.Run("toggle", "toggle-all");

        Assert.AreEqual("b|c", unlimited.Marks);
        Assert.AreEqual("b|c", limited.Marks);
    }

    [TestMethod]
    [DataRow("clear-selection")]
    [DataRow("clear-multi")]
    public async Task ClearSelection_UnmarksEveryItem_EvenOnesTheQueryHides(string name)
    {
        SelectionHarness harness = new("a|b|c", Unlimited);
        await harness.Run("select-all");
        harness.Show("c");

        await harness.Run(name);

        Assert.AreEqual(string.Empty, harness.Marks);
    }
}
