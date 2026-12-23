using Snip.Gdu.Analysis;
using Snip.Gdu.Tui.Input;

namespace Snip.Gdu.Tui.Listing;

[TestClass]
public sealed class DirectoryBrowserTests
{
    private readonly DirectoryBrowser browser = new(new DiskItemOrder('/'), default);

    [TestMethod]
    [DataRow(nameof(Movement.Last), 0, 3)]
    [DataRow(nameof(Movement.First), 3, 0)]
    [DataRow(nameof(Movement.Up), 0, 0)]
    [DataRow(nameof(Movement.Down), 3, 3)]
    [DataRow(nameof(Movement.PageDown), 0, 2)]
    [DataRow(nameof(Movement.PageUp), 3, 1)]
    [DataRow(nameof(Movement.None), 2, 2)]
    public void Move_StaysAmongTheRows(string movement, int from, int expected)
    {
        browser.Show(FixtureTree.Scan("/work/t"));
        browser.ScrollToSelection(2);
        for (int step = 0; step < from; step++)
        {
            browser.Move(Movement.Down);
        }

        browser.Move(Enum.Parse<Movement>(movement));

        Assert.AreEqual(expected, browser.SelectedRow);
    }

    [TestMethod]
    public void ScrollToSelection_KeepsTheSelectionInViewAndTheSpaceFull()
    {
        browser.Show(FixtureTree.Scan("/work/t"));
        List<int> first = [];
        foreach ((Movement movement, int height) in ((Movement, int)[])[(Movement.None, 2), (Movement.Last, 2), (Movement.Up, 2), (Movement.First, 2), (Movement.Last, 3), (Movement.None, 9), (Movement.None, 0)])
        {
            browser.Move(movement);
            browser.ScrollToSelection(height);
            first.Add(browser.FirstVisibleRow);
        }

        Assert.AreSequenceEqual([0, 2, 2, 0, 1, 0, 3], first);
    }

    [TestMethod]
    public void ToggleIgnored_LeavesTheItemOutAndTakesItBackIn()
    {
        browser.Show(FixtureTree.Scan("/work/t"));

        browser.ToggleIgnored();
        (long usage, int selected) = (browser.Totals.DiskUsage, browser.SelectedRow);
        browser.Move(Movement.First);
        browser.ToggleIgnored();

        Assert.AreEqual(6009, usage);
        Assert.AreEqual(1, selected);
        Assert.AreEqual(76009, browser.Totals.DiskUsage);
        Assert.IsFalse(browser.Rows[0].IsIgnored);
    }

    [TestMethod]
    public void ToggleIgnored_OnTheParentRow_DoesNothing()
    {
        browser.Show(FixtureTree.Scan("/work/t"));
        browser.Move(Movement.Down);
        browser.OpenSelected();

        browser.ToggleIgnored();

        Assert.IsNull(browser.Rows[0].Item);
        Assert.AreEqual(0, browser.SelectedRow);
        Assert.IsFalse(browser.Rows.Any(row => row.IsIgnored));
    }

    [TestMethod]
    public void ChangeColumns_ApparentSize_SortsBySizeByIt()
    {
        browser.Show(FixtureTree.Scan("/work/t"));

        browser.ChangeColumns(new ListingColumns(true, true, false, false));

        Assert.AreEqual("empty", browser.Rows[2].Item!.Name);
        Assert.AreEqual((70000L, 70000L), browser.BarMaxima);
        Assert.AreEqual(DiskSortKey.Size, browser.SortKey);
    }

    [TestMethod]
    public void Show_SeveralRoots_IsTheVirtualTop()
    {
        browser.Show(FixtureTree.Scan("/work/u", "/work/t"));
        string top = browser.CurrentPath;

        browser.Move(Movement.Down);
        browser.OpenSelected();
        string opened = browser.CurrentPath;
        browser.OpenParent();

        Assert.AreEqual("(multiple)", top);
        Assert.AreEqual("/work/u", opened);
        Assert.AreEqual(1, browser.SelectedRow);
    }

    [TestMethod]
    public void Show_AFile_ListsNothing()
    {
        browser.Show(FixtureTree.Scan("/work/t/big.bin"));

        browser.ChangeColumns(new ListingColumns(false, true, false, false));

        Assert.AreEqual("/work/t/big.bin", browser.CurrentPath);
        Assert.IsEmpty(browser.Rows);
        Assert.AreEqual((0L, 0L), browser.BarMaxima);
    }

    [TestMethod]
    public void ListAgain_AfterItemsWentAway_KeepsTheRowOrTheLastOne()
    {
        browser.Show(FixtureTree.Scan("/work/t"));
        browser.Move(Movement.Last);

        browser.ListAgain();
        int kept = browser.SelectedRow;
        browser.ReplaceCurrent(FixtureTree.Scan("/work/u"));
        browser.ListAgain();

        Assert.AreEqual(3, kept);
        Assert.AreEqual(0, browser.SelectedRow);
        Assert.AreEqual("x", browser.SelectedItem?.Name);
    }

    [TestMethod]
    public void ReplaceCurrent_ListsTheNewItemFromItsFirstRow()
    {
        browser.Show(FixtureTree.Scan("/work/t"));
        browser.Move(Movement.Last);

        browser.ReplaceCurrent(FixtureTree.Scan("/work/t"));

        Assert.AreEqual(0, browser.SelectedRow);
        Assert.HasCount(4, browser.Rows);
    }

    [TestMethod]
    public void MarkedItems_AreUnmarkedInAnotherDirectory()
    {
        browser.Show(FixtureTree.Scan("/work/t"));
        browser.Move(Movement.Down);
        browser.MarkedItems.Add(browser.SelectedItem!);
        browser.SortBy(DiskSortKey.Name);
        int sorted = browser.MarkedItems.Count;

        browser.OpenSelected();

        Assert.AreEqual(1, sorted);
        Assert.IsEmpty(browser.MarkedItems);
        Assert.IsNull(browser.SelectedItem);
    }

    [TestMethod]
    public void Filter_KeepsBarsPartsOfAllItems_AndIgnoredRowsByIndex()
    {
        browser.Show(FixtureTree.Scan("/work/t"));
        browser.ToggleIgnored();

        browser.Filter(ListingFilterKind.Name, "a");

        Assert.AreEqual("a", browser.Rows.Single().Item!.Name);
        Assert.IsTrue(browser.Rows[0].IsIgnored);
        Assert.AreEqual(0, browser.Totals.DiskUsage);
        Assert.AreEqual((6009L, 6521L), browser.BarMaxima);
    }

    [TestMethod]
    public void Filter_ListsFromTheFirstRowOfThoseShown_WithNothingMarked()
    {
        browser.Show(FixtureTree.Scan("/work/t"));
        browser.Move(Movement.Last);
        browser.MarkedItems.Add(browser.SelectedItem!);

        browser.Filter(ListingFilterKind.Name, "i");
        string? selected = browser.SelectedItem?.Name;
        browser.MarkedItems.Add(browser.SelectedItem!);
        browser.CloseFilter(ListingFilterKind.Name);

        Assert.AreEqual("big.bin", selected);
        Assert.IsEmpty(browser.MarkedItems);
        Assert.HasCount(4, browser.Rows);
    }

    [TestMethod]
    [DataRow("Name")]
    [DataRow("Type")]
    public void OpenFilter_UnmarksButKeepsTheSelectedRow(string kind)
    {
        browser.Show(FixtureTree.Scan("/work/t"));
        browser.Move(Movement.Last);
        browser.MarkedItems.Add(browser.SelectedItem!);

        browser.OpenFilter(Enum.Parse<ListingFilterKind>(kind));

        Assert.IsEmpty(browser.MarkedItems);
        Assert.AreEqual(3, browser.SelectedRow);
    }
}
