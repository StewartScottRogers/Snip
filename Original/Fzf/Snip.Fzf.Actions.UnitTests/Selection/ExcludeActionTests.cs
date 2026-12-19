namespace Snip.Fzf.Actions.Selection;

// Measured with the pinned fzf 0.76.0 under script in WSL on 2026-12-18, input "a b c" (see AcceptActionTests):
// --bind ctrl-x:exclude, ctrl-x, Enter prints b; ctrl-x three times then Enter exits 1.
[TestClass]
public sealed class ExcludeActionTests
{
    [TestMethod]
    public async Task Exclude_RemovesTheItemUnderTheCursor_AndItsMark()
    {
        SelectionHarness harness = new("a|b|c", multi: int.MaxValue);
        await harness.Run("select-all");

        await harness.Run("exclude");

        Assert.AreEqual("0", Excluded(harness));
        Assert.AreEqual("b|c", harness.Marks);
    }

    [TestMethod]
    public async Task Exclude_OnAnEmptyList_ExcludesNothing()
    {
        SelectionHarness harness = new("a|b|c");
        harness.Show(string.Empty);

        await harness.Run("exclude");

        Assert.IsEmpty(harness.Finder.Exclusions);
    }

    [TestMethod]
    public async Task ExcludeMulti_RemovesTheMarkedItemsInMarkingOrder_AndClearsTheMarks()
    {
        SelectionHarness harness = new("a|b|c", multi: int.MaxValue);
        harness.Selection.SetCursor(2);
        await harness.Run("toggle");
        harness.Selection.SetCursor(0);
        await harness.Run("toggle");

        await harness.Run("exclude-multi");

        Assert.AreEqual("2,0", Excluded(harness));
        Assert.AreEqual(string.Empty, harness.Marks);
    }

    [TestMethod]
    public async Task ExcludeMulti_WithoutMarks_RemovesTheItemUnderTheCursor()
    {
        // fzf -m --bind ctrl-x:exclude-multi: ctrl-x, Enter prints b.
        SelectionHarness harness = new("a|b|c", multi: int.MaxValue);

        await harness.Run("exclude-multi");

        Assert.AreEqual("0", Excluded(harness));
    }

    [TestMethod]
    public async Task ExcludeMulti_WithNothingMarkedOrMatched_SearchesAgainExcludingNothing()
    {
        SelectionHarness harness = new("a|b|c");
        harness.Show(string.Empty);

        await harness.Run("exclude-multi");

        Assert.AreEqual(string.Empty, Excluded(harness));
    }

    private static string Excluded(SelectionHarness harness) => string.Join(",", harness.Finder.Exclusions.Single());
}
