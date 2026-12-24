using Snip.Gdu.Analysis;
using Snip.Gdu.Report.Json;
using Snip.Gdu.Scanner;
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

    /// <summary>gdu shows the same sum, -396.8 PiB.</summary>
    [TestMethod]
    public void Show_SizesThatAddUpToMoreThanAnInt64Holds_WrapsTheTotalsAround()
    {
        const string Export = """[1,2,{"progname":"gdu"},[{"name":"/l"},{"name":"a","asize":9e18,"dsize":9e18},[{"name":"b","gdu_asize":9e18,"gdu_dsize":9e18,"items":9223372036854774784}]]]""";

        browser.Show(JsonAnalysisReader.Read(Export, false).Root!);

        Assert.AreEqual(new ListingTotals(-446744073709551616, -446744073709551616, 9223372036854774785), browser.Totals);
        Assert.AreEqual((-446744073709551616, -446744073709551616, 9223372036854774784), browser.BarMaxima);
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
        Assert.AreEqual((70000L, 70000L, 3L), browser.BarMaxima);
        Assert.AreEqual("size", browser.SortName);
    }

    [TestMethod]
    [DataRow("", "", "size", new[] { "big.bin", "a", "link", "empty" })]
    [DataRow("size", "asc", "size", new[] { "empty", "link", "a", "big.bin" })]
    [DataRow("name", "asc", "name", new[] { "a", "big.bin", "empty", "link" })]
    [DataRow("name", "desc", "name", new[] { "link", "empty", "big.bin", "a" })]
    [DataRow("name", "ASC", "name", new[] { "link", "empty", "big.bin", "a" })]
    [DataRow("nosuch", "asc", "nosuch", new[] { "empty", "link", "a", "big.bin" })]
    [DataRow("Name", "", "Name", new[] { "big.bin", "a", "link", "empty" })]
    public void StartSortedBy_NamesAndOrders_AreTakenAsGduTakesThem(string name, string order, string expectedName, string[] expected)
    {
        browser.StartSortedBy(name, order);

        browser.Show(FixtureTree.Scan("/work/t"));

        Assert.AreEqual(expectedName, browser.SortName);
        Assert.AreSequenceEqual(expected, browser.Rows.Select(row => row.Item!.Name));
    }

    [TestMethod]
    [DataRow("itemCount", "a")]
    [DataRow("mtime", "late")]
    public void StartSortedBy_CountOrTime_ListsTheLargestFirst(string name, string first)
    {
        FixtureTree tree = new();
        tree.Add("/work/t/late", ScanEntryKind.RegularFile, 1);
        tree.Touch("/work/t/late", FixtureTree.Modified.AddDays(1));
        browser.StartSortedBy(name, string.Empty);

        browser.Show(tree.ScanWith(IncludeEverythingScanFilter.Instance, "/work/t").Root!);

        Assert.AreEqual(first, browser.Rows[0].Item!.Name);
    }

    // As gdu does (measured): the same name turns the order round, any other starts ascending.
    [TestMethod]
    [DataRow("size", "asc", DiskSortOrder.Descending)]
    [DataRow("size", "desc", DiskSortOrder.Ascending)]
    [DataRow("name", "asc", DiskSortOrder.Ascending)]
    [DataRow("nosuch", "asc", DiskSortOrder.Ascending)]
    public void SortBy_AfterAnOrderFromTheConfigFile_StartsAscendingUnlessItIsTheSame(string name, string order, DiskSortOrder expected)
    {
        browser.StartSortedBy(name, order);
        browser.Show(FixtureTree.Scan("/work/t"));

        browser.SortBy(DiskSortKey.Size);

        Assert.AreEqual("size", browser.SortName);
        Assert.AreEqual(expected, browser.SortOrder);
    }

    // Measured: with -a gdu sorts by apparent size only when the name is size.
    [TestMethod]
    [DataRow("size", "minus")]
    [DataRow("nosuch", "plus")]
    public void StartSortedBy_WithApparentSizes_OnlySizeFollowsThem(string name, string first)
    {
        const string Export = """[1,2,{"progname":"gdu"},[{"name":"/l"},{"name":"plus","asize":1,"dsize":900},{"name":"minus","asize":900,"dsize":1}]]""";
        browser.ChangeColumns(new ListingColumns(ShowApparentSize: true, false, false, false));
        browser.StartSortedBy(name, "desc");

        browser.Show(JsonAnalysisReader.Read(Export, false).Root!);

        Assert.AreEqual(first, browser.Rows[0].Item!.Name);
    }

    [TestMethod]
    public void BarMaxima_RelativeSizes_AreTheLargestOfEachDirectory()
    {
        browser.ChangeColumns(new ListingColumns(false, ShowRelativeSize: true, false, false));
        browser.Show(FixtureTree.Scan("/work/t"));
        (long, long, long ItemCount) root = browser.BarMaxima;
        browser.Move(Movement.Down);

        browser.OpenSelected();

        Assert.AreEqual((70000L, 70000L, 3L), root);
        Assert.AreEqual((5000L, 5000L, 1L), browser.BarMaxima);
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
        Assert.AreEqual((0L, 0L, 0L), browser.BarMaxima);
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
        Assert.AreEqual((6009L, 6521L, 4L), browser.BarMaxima);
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
    public void Top_BeforeATreeIsListed_IsNone() => Assert.IsNull(browser.Top);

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
