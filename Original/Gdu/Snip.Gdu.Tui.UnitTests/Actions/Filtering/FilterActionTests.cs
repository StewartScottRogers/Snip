using Snip.Gdu.Tui.Actions.Deletion;
using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Listing;
using Snip.Gdu.Tui.Screen;

namespace Snip.Gdu.Tui.Actions.Filtering;

[TestClass]
public sealed class FilterActionTests
{
    private readonly SessionDriver driver = SessionDriver.Showing(null, "/work/t");

    [TestMethod]
    public void Name_FiltersWhileTyping_AndCountsOnlyWhatIsShown()
    {
        string[] opened = driver.Type("/").Rows(100);
        string[] typed = driver.Type("BI").Rows(100);

        Assert.AreEqual("Name:            Total disk usage: 74.2 KiB Apparent size: 74.7 KiB Items: 7 Sorting by: size desc", opened[^1]);
        Assert.AreEqual("   68.4 KiB █████████▏▏big.bin", typed[2]);
        Assert.AreEqual(string.Empty, typed[3]);
        Assert.AreEqual("Name: BI         Total disk usage: 68.4 KiB Apparent size: 68.4 KiB Items: 1 Sorting by: size desc", typed[^1]);
    }

    /// <summary>gdu still draws the dropped marks once a filter is opened, until something is typed (ADR-0318).</summary>
    [TestMethod]
    public void Marks_AreCountedAfterTheLine_AndNotOnceTheyAreDropped()
    {
        string opened = driver.Type(" /").Rows(130)[^1];
        string marked = driver.Type("i").Press(KeyKind.Enter).Type(" ").Rows(130)[^1];
        string typed = driver.Type("/n").Rows(130)[^1];

        Assert.DoesNotContain("Selected items", opened);
        Assert.Contains(" Selected items: 1 Total disk usage: ", marked);
        Assert.StartsWith("Name: i", marked);
        Assert.DoesNotContain("Selected items", typed);
    }

    [TestMethod]
    public void Type_IsNamedInTheFooter_BeforeTheTimeFilter()
    {
        SessionDriver filtered = SessionDriver.Showing(new GduTuiOptions { TimeFilterText = " Filtered by: x" }, "/work/t").Type("Tbin");

        ScreenBuffer screen = filtered.Session.Draw(160, 10);
        string footer = SessionDriver.Rows(screen)[^1];

        Assert.StartsWith("Type: bin ", footer);
        Assert.EndsWith(" Sorting by: size desc Type filter: bin Filtered by: x", footer);
        int text = footer.IndexOf("bin Filtered", StringComparison.Ordinal);
        Assert.AreEqual(filtered.Session.Theme.Footer with { Foreground = TerminalColour.Rgb(0xFFFFFF), IsBold = true }, screen[9, text].Style);
        Assert.AreEqual(filtered.Session.Theme.Footer, screen[9, text + 4].Style);
        Assert.EndsWith(" Sorting by: size desc Filtered by: x", filtered.Press(KeyKind.Escape).Rows(160)[^1]);
    }

    [TestMethod]
    public void Typing_KeepsEveryKeyFromTheListing()
    {
        driver.Type("/qd?T/ j");

        Assert.IsNull(driver.Session.Outcome);
        Assert.AreEqual("qd?T/ j", driver.Session.Browser.Filters[ListingFilterKind.Name]);
        Assert.IsNull(driver.Session.Browser.Filters[ListingFilterKind.Type]);
    }

    [TestMethod]
    public void Interrupt_WhileTyping_EndsTheUi()
    {
        driver.Type("/a").Press(KeyKind.Interrupt);

        Assert.IsNotNull(driver.Session.Outcome);
    }

    [TestMethod]
    [DataRow(nameof(KeyKind.Enter))]
    [DataRow(nameof(KeyKind.Tab))]
    [DataRow(nameof(KeyKind.BackTab))]
    public void LeavingTheLine_KeepsTheFilter_AndTheListingHasTheKeys(string key)
    {
        driver.Type("/i").Press(Enum.Parse<KeyKind>(key)).Type("j");

        Assert.AreEqual("i", driver.Session.Browser.Filters[ListingFilterKind.Name]);
        Assert.AreEqual("link", driver.Session.Browser.SelectedItem?.Name);
        Assert.IsNull(driver.Session.Draw(100, 10).Cursor);
    }

    [TestMethod]
    public void Escape_ClosesTheLine_AndListsEverythingFromTheFirstRow()
    {
        driver.Type("/i").Press(KeyKind.Enter).Type("j/").Press(KeyKind.Escape);

        Assert.HasCount(4, driver.Session.Browser.Rows);
        Assert.AreEqual(0, driver.Session.Browser.SelectedRow);
        Assert.StartsWith(" Total disk usage: ", driver.Rows()[^1]);
    }

    [TestMethod]
    public void Escape_InTheListing_KeepsTheFilter()
    {
        driver.Type("/i").Press(KeyKind.Enter, KeyKind.Escape);

        Assert.HasCount(2, driver.Session.Browser.Rows);
    }

    [TestMethod]
    public void Tab_InTheListing_GoesBackToTheNameLineFirst()
    {
        driver.Type("Tbin").Press(KeyKind.Enter).Type("/b").Press(KeyKind.Enter, KeyKind.Tab).Type("x");
        string? name = driver.Session.Browser.Filters[ListingFilterKind.Name];
        driver.Press(KeyKind.Escape, KeyKind.Tab).Type("x");

        Assert.AreEqual("bx", name);
        Assert.AreEqual("binx", driver.Session.Browser.Filters[ListingFilterKind.Type]);
    }

    [TestMethod]
    public void Tab_WithNoLineOpen_DoesNothing()
    {
        driver.Type("/").Press(KeyKind.Escape, KeyKind.Tab).Type("j");

        Assert.AreEqual(1, driver.Session.Browser.SelectedRow);
    }

    [TestMethod]
    public void KeyThatLeavesTheText_KeepsTheSelectedRow()
    {
        driver.Type("/i").Press(KeyKind.Enter).Type("j/").Press(KeyKind.Left, KeyKind.Down, KeyKind.Enter);
        int kept = driver.Session.Browser.SelectedRow;
        driver.Type("/").Press(KeyKind.Delete, KeyKind.Enter);

        Assert.AreEqual(1, kept);
        Assert.AreEqual(0, driver.Session.Browser.SelectedRow);
    }

    [TestMethod]
    public void NothingLeft_KeysDoNothing()
    {
        driver.Type("/zzz").Press(KeyKind.Enter, KeyKind.Enter, KeyKind.Down, KeyKind.Right, KeyKind.End, KeyKind.PageUp).Type("IdejkGg");

        Assert.IsNull(driver.Session.Browser.SelectedItem);
        Assert.AreEqual("Name: zzz        Total disk usage: 0 B Apparent size: 0 B Items: 0 Sorting by: size desc", driver.Rows(100)[^1]);
    }

    [TestMethod]
    public void AnotherDirectory_ClosesBothLines()
    {
        driver.Type("/a").Press(KeyKind.Enter).Type("Tx").Press(KeyKind.Enter, KeyKind.Enter);

        Assert.AreEqual("/work/t/a", driver.Session.Browser.CurrentPath);
        Assert.IsEmpty(driver.Session.Browser.Filters.Open);
        Assert.HasCount(3, driver.Session.Browser.Rows);
        Assert.StartsWith("Name:  ", driver.Type("/").Rows()[^1]);
    }

    [TestMethod]
    public void NothingListed_OpensNoLine()
    {
        SessionDriver empty = new();

        empty.Type("/");

        Assert.IsEmpty(empty.Session.Browser.Filters.Open);
    }

    // Widths and colours as the pinned gdu 6.0.0 drew them in a pseudo-terminal.
    [TestMethod]
    [DataRow(110, 15, 30)]
    [DataRow(36, 5, 10)]
    [DataRow(10, 1, 2)]
    public void BothLines_ShareTheFooterAsGduDoes(int columns, int type, int totals)
    {
        driver.Type("/i").Press(KeyKind.Enter).Type("Tbin");

        ScreenBuffer screen = driver.Session.Draw(columns, 6);

        CellStyle label = new(TerminalColour.Palette(11), TerminalColour.Palette(0));
        Assert.AreEqual(("N", label), (screen[5, 0].Text, screen[5, 0].Style));
        Assert.AreEqual(("T", label), (screen[5, type].Text, screen[5, type].Style));
        Assert.AreNotEqual(driver.Session.Theme.Footer.Background, screen[5, totals - 1].Style.Background);
        Assert.AreEqual(driver.Session.Theme.Footer.Background, screen[5, totals].Style.Background);
        Assert.AreEqual(columns < 40 ? null : (5, type + 9), screen.Cursor);
    }

    [TestMethod]
    public void Field_HasGdusColours()
    {
        ScreenBuffer coloured = driver.Type("/i").Session.Draw(110, 6);
        ScreenBuffer plain = SessionDriver.Showing(new GduTuiOptions { UseColours = false }, "/work/t").Type("/i").Session.Draw(110, 6);

        Assert.AreEqual(new CellStyle(TerminalColour.Palette(15), TerminalColour.Palette(12)), coloured[5, 6].Style);
        Assert.AreEqual(new CellStyle(TerminalColour.Rgb(0xFFFFFF), TerminalColour.Rgb(0x646464)), plain[5, 6].Style);
    }

    [TestMethod]
    public void Rescan_KeepsTheFilter()
    {
        FixtureTree disk = new();
        SessionDriver scanning = SessionDriver.Showing(new GduTuiOptions { NewScan = disk.NewScans(Snip.Gdu.Scanner.IncludeEverythingScanFilter.Instance) }, "/work/t");

        scanning.Type("/a").Press(KeyKind.Enter).Type("r").FinishWork();

        Assert.HasCount(1, scanning.Session.Browser.Rows);
        Assert.AreEqual("a", scanning.Session.Browser.Filters[ListingFilterKind.Name]);
    }

    [TestMethod]
    [DataRow("/a", false)]
    [DataRow("/a", true)]
    [DataRow("Tzzz", false)]
    [DataRow("Tzzz", true)]
    public void MarkedItemHiddenByAFilter_IsNeitherDeletedNorEmptied(string typed, bool empties)
    {
        FakeDeletionFiles files = new();
        driver.Type(" ");
        Assert.AreEqual("big.bin", driver.Session.Browser.MarkedItems.Single().Name);

        driver.Type(typed).Press(KeyKind.Enter);
        new DeletionAction(empties ? DeletionMode.Empty : DeletionMode.Delete, files).Run(driver.Session);
        string question = driver.All(110, 24);
        driver.Press(KeyKind.Right, KeyKind.Enter).FinishWork();

        Assert.IsEmpty(driver.Session.Browser.MarkedItems);
        Assert.Contains("\"a\"?", question);
        Assert.AreEqual(DiskEntryKind.File, files.KindOf("/work/t/big.bin"));
        Assert.DoesNotContain(change => change.Contains("big.bin", StringComparison.Ordinal), files.Changes);
        Assert.IsNotEmpty(files.Changes);
    }

    [TestMethod]
    [DataRow("/")]
    [DataRow("T")]
    public void MarksMadeUnderAFilter_LastUntilItsTextChanges(string key)
    {
        driver.Type(key).Press(KeyKind.Enter).Type(" " + key).Press(KeyKind.Left);
        int reopened = driver.Session.Browser.MarkedItems.Count;

        driver.Type("b");

        Assert.AreEqual(1, reopened);
        Assert.IsEmpty(driver.Session.Browser.MarkedItems);
    }
}
