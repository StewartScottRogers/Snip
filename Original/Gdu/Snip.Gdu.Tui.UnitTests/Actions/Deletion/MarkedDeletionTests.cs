using Snip.Gdu.Report.Json;
using Snip.Gdu.Scanner;
using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Loading;
using Snip.Gdu.Tui.Screen;
using Snip.SideEffects;
using Snip.UnixPaths;

namespace Snip.Gdu.Tui.Actions.Deletion;

/// <summary><see cref="DeletionAction"/> on marked items, as gdu 6.0.0 did it in a pseudo-terminal. The rows are big.bin, a, link and empty.</summary>
[TestClass]
public sealed class MarkedDeletionTests
{
    private readonly FakeDeletionFiles files = new();

    [TestMethod]
    public void Run_Marked_AsksForTheirNumberInBoldWithNoChosen()
    {
        SessionDriver driver = Delete(SessionDriver.Showing(null, "/work/t").Type("  "));

        ScreenBuffer screen = driver.Session.Draw(110, 24);

        Assert.AreSequenceEqual(
            [
                "╔═════════════════════════════════════════╗",
                "║                                         ║",
                "║   Are you sure you want to delete 2     ║",
                "║                 items?                  ║",
                "║                                         ║",
                "║    no     yes     don't ask me again    ║",
                "║                                         ║",
                "╚═════════════════════════════════════════╝",
            ],
            SessionDriver.Rows(screen)[8..16].Select(row => row[33..]));
        CellStyle text = new(TerminalColour.Palette(15), TerminalColour.Palette(0));
        Assert.AreEqual(text, screen[10, 35 + 2].Style);
        Assert.AreEqual("2", screen[10, 69].Text);
        Assert.AreEqual(text with { IsBold = true }, screen[10, 69].Style);
        Assert.AreEqual(text, screen[11, 51].Style);
    }

    [TestMethod]
    public void Run_OneMarked_AsksForItAndLeavesTheSelectedItem()
    {
        SessionDriver driver = Run(SessionDriver.Showing(null, "/work/t").Type(" "), DeletionMode.Empty);
        string question = driver.All(110, 24);

        Yes(driver).FinishWork();

        Assert.Contains("Are you sure you want to empty 1 items?", question);
        Assert.AreSequenceEqual(["truncate /work/t/big.bin"], files.Changes);
    }

    [TestMethod]
    [DataRow("Enter")]
    [DataRow("Escape")]
    public void Run_NotAnsweredYes_DeletesNothingAndKeepsTheMarks(string answer)
    {
        SessionDriver driver = Delete(SessionDriver.Showing(null, "/work/t").Type("  ")).Press(Enum.Parse<KeyKind>(answer)).FinishWork();

        Assert.IsEmpty(files.Changes);
        Assert.HasCount(2, driver.Session.Browser.MarkedItems);
    }

    [TestMethod]
    public void Run_AnsweredYes_DeletesExactlyTheMarkedOnesAndTakesThemOutOfTheTotals()
    {
        SessionDriver driver = SessionDriver.Showing(null, "/work/t").Type(" j ");

        Yes(Delete(driver)).FinishWork();

        Assert.AreSequenceEqual(["delete /work/t/big.bin", "delete /work/t/link"], files.Changes);
        Assert.AreSequenceEqual(["    5.9 KiB ██████████▏/a", "e       0 B           ▏/empty", ""], driver.Rows()[2..5]);
        Assert.StartsWith(" Total disk usage: 5.9 KiB Apparent size: 6.4 KiB Items: 5 ", driver.Rows()[^1]);
        Assert.AreEqual("empty", driver.Session.Browser.SelectedItem!.Name);
        Assert.AreEqual(DiskEntryKind.File, files.KindOf("/outside/precious"));
    }

    [TestMethod]
    public void Run_OnTheParentRowWithEverythingMarked_LeavesThatRowAlone()
    {
        SessionDriver driver = SessionDriver.Showing(null, "/work/t").Type("jlj  g");

        Yes(Delete(driver)).FinishWork();

        Assert.AreSequenceEqual([new string(' ', 23) + "/..", ""], driver.Rows()[2..4]);
        Assert.AreEqual(DiskEntryKind.Directory, files.KindOf("/work/t/a"));
        Assert.StartsWith("   68.4 KiB", driver.Type("h").Rows()[2]);
        Assert.Contains(" Items: 4 ", driver.Rows()[^1]);
    }

    [TestMethod]
    public void Run_WhileDeleting_NamesEachItemInTurnAndCountsWhatIsLeftWhenQuitting()
    {
        SessionDriver driver = Delete(SessionDriver.Showing(null, "/work/t").Type("  "));
        List<string> screens = [];
        files.BeforeChange = path =>
        {
            driver.Type("q");
            screens.Add(path + driver.All(110, 24));
            driver.Press(KeyKind.Escape);
            screens.Add(driver.All(110, 24));
        };

        Yes(driver).FinishWork();

        Assert.StartsWith("/work/t/big.bin", screens[0]);
        Assert.Contains("║        2 deletions are still running.        ║", screens[0]);
        Assert.Contains("║   Quitting now leaves them undone, and an    ║", screens[0]);
        Assert.Contains("║       item being deleted half removed.       ║", screens[0]);
        Assert.Contains("Deleting big.bin...", screens[1]);
        Assert.StartsWith("/work/t/a/", screens[2]);
        Assert.Contains("A deletion is still running.", screens[2]);
        Assert.Contains("Deleting a...", screens[3]);
        Assert.IsNull(driver.Session.Outcome);
    }

    [TestMethod]
    public void Run_OneOfSeveralFails_DeletesNoneAfterItAndKeepsThoseMarked()
    {
        files.Failures["/work/t/a/b/two.json"] = "in use";
        SessionDriver driver = SessionDriver.Showing(null, "/work/t").Type("   ");

        Yes(Delete(driver)).FinishWork();
        string shown = driver.All(110, 24);
        driver.Press(KeyKind.Enter);

        Assert.Contains("Can't delete a: RemoveAll a: in use", shown);
        Assert.AreSequenceEqual(["delete /work/t/big.bin", "delete /work/t/a/one.txt"], files.Changes);
        Assert.AreSequenceEqual(
            ["    5.9 KiB █████████▉▏✓ /a", "@       9 B           ▏✓ link", "e       0 B           ▏  /empty"],
            driver.Rows()[2..5]);
        Assert.StartsWith(" Selected items: 2 Total disk usage: 5.9 KiB", driver.Rows()[^1]);
        Assert.AreEqual(0, driver.Session.Browser.SelectedRow);
    }

    [TestMethod]
    public void Run_TheFirstFails_DeletesNothingAndKeepsTheSelectedRow()
    {
        files.Failures["/work/t/big.bin"] = "in use";
        SessionDriver driver = SessionDriver.Showing(null, "/work/t").Type("  ");

        Yes(Delete(driver)).FinishWork();

        Assert.IsEmpty(files.Changes);
        Assert.HasCount(2, driver.Session.Browser.MarkedItems);
        Assert.AreEqual(2, driver.Session.Browser.SelectedRow);
    }

    [TestMethod]
    public void Run_EmptyWithALinkAmongThem_StopsAtTheLinkAndNeverGoesThroughIt()
    {
        SessionDriver driver = SessionDriver.Showing(null, "/work/t").Type("   ");

        Yes(Run(driver, DeletionMode.Empty)).FinishWork();

        Assert.Contains("Can't empty link: only regular files", driver.All(150, 24));
        Assert.AreEqual(DiskEntryKind.Directory, files.KindOf("/work/t/a"));
        Assert.AreEqual(DiskEntryKind.Missing, files.KindOf("/work/t/a/one.txt"));
        Assert.AreEqual(DiskEntryKind.Link, files.KindOf("/work/t/link"));
        Assert.DoesNotContain(change => change.Contains("outside"), files.Changes);
        Assert.AreEqual("link", driver.Session.Browser.MarkedItems.Single().Name);
        Assert.StartsWith(" Selected items: 1 Total disk usage: ", driver.Press(KeyKind.Enter).Rows()[^1]);
    }

    [TestMethod]
    public void Run_GoneOrRenamedSinceMarked_LeavesTheNewNameAndListsNeither()
    {
        SessionDriver driver = SessionDriver.Showing(null, "/work/t").Type("  ");
        files.Entries.Remove("/work/t/big.bin");
        files.Entries["/work/t/renamed"] = DiskEntryKind.File;

        Yes(Delete(driver)).FinishWork();

        Assert.AreEqual(DiskEntryKind.File, files.KindOf("/work/t/renamed"));
        Assert.DoesNotContain("delete /work/t/big.bin", files.Changes);
        Assert.StartsWith("@ ", driver.Rows()[2]);
    }

    [TestMethod]
    [DataRow("Delete", "/work/t/a")]
    [DataRow("Empty", null)]
    public void Run_DirectoryReplacedByALinkSinceMarked_NeverTouchesWhatItLeadsTo(string mode, string? deleted)
    {
        SessionDriver driver = SessionDriver.Showing(null, "/work/t").Type("j ");
        foreach (string path in files.Entries.Keys.Where(path => path.StartsWith("/work/t/a/", StringComparison.Ordinal)).ToArray())
        {
            files.Entries.Remove(path);
        }

        files.Entries["/work/t/a"] = DiskEntryKind.Link;

        Yes(Run(driver, Enum.Parse<DeletionMode>(mode))).FinishWork();

        Assert.AreSequenceEqual(deleted is null ? [] : ["delete " + deleted], files.Changes);
        Assert.AreEqual(DiskEntryKind.File, files.KindOf("/outside/precious"));
    }

    [TestMethod]
    public void Run_AMarkBelowTheListedDirectory_IsNotActedOn()
    {
        SessionDriver driver = SessionDriver.Showing(null, "/work/t").Type("j ");
        DiskDirectory marked = (DiskDirectory)driver.Session.Browser.MarkedItems.Single();
        driver.Session.Browser.MarkedItems.UnionWith(marked.Children);

        Yes(Delete(driver)).FinishWork();

        Assert.HasCount(4, files.Changes);
        Assert.AreEqual("delete /work/t/a", files.Changes[^1]);
        Assert.IsEmpty(driver.Session.Browser.MarkedItems);
    }

    [TestMethod]
    public void Run_OnlyMarksOfAnOldScan_DoesNothingNotEvenToTheSelectedItem()
    {
        SessionDriver driver = SessionDriver.Showing(null, "/work/t").Type(" ");
        driver.Session.Browser.ReplaceCurrent(FixtureTree.Scan("/work/t"));
        driver.Session.Browser.MarkedItems.Add(FixtureTree.Scan("/work/t"));

        Delete(driver).FinishWork();

        Assert.IsEmpty(files.Changes);
        Assert.DoesNotContain("═", driver.All());
    }

    [TestMethod]
    public void Run_ARefusedItemAmongThem_TouchesNoneOfThem()
    {
        FixtureTree tree = new();
        tree.Add("/work/t/zz" + PathBytes.TextOf([0xFF]), ScanEntryKind.RegularFile, 1);
        SessionDriver driver = new();
        driver.Session.List(new TreeLoadResult(tree.ScanWith(IncludeEverythingScanFilter.Instance, "/work/t").Root, null));

        Delete(driver.Type("     ")).FinishWork();

        Assert.HasCount(5, driver.Session.Browser.MarkedItems);
        Assert.Contains("whose path is not valid", driver.All(150, 24));
        Assert.IsEmpty(files.Changes);
    }

    [TestMethod]
    public void Run_SeveralRoots_CanBeEmptiedButNotDeleted()
    {
        SessionDriver driver = SessionDriver.Showing(null, "/work/t", "/work/u").Type("  ");
        string refused = Delete(driver).All(110, 24);

        Yes(Run(driver.Press(KeyKind.Enter), DeletionMode.Empty)).FinishWork();

        Assert.Contains("Can't delete t: a scanned root", refused);
        Assert.AreEqual(DiskEntryKind.Directory, files.KindOf("/work/t"));
        Assert.AreEqual(DiskEntryKind.Missing, files.KindOf("/work/t/a"));
        Assert.AreEqual(DiskEntryKind.Directory, files.KindOf("/work/u"));
        Assert.AreEqual(DiskEntryKind.Missing, files.KindOf("/work/u/x"));
    }

    [TestMethod]
    public void Run_AListingReadFromAnExport_ActsOnTheMarkedNames()
    {
        string export = """[1,2,{"progname":"gdu"},[{"name":"/work/t"},{"name":"big.bin","asize":3,"dsize":3},[{"name":"a"},{"name":"one.txt","asize":2,"dsize":2}],{"name":"link","asize":1,"dsize":1}]]""";
        SessionDriver driver = new();
        driver.Session.List(new TreeLoadResult(JsonAnalysisReader.Read(export, false).Root, null));

        Yes(Delete(driver.Type(" j "))).FinishWork();

        Assert.AreSequenceEqual(["delete /work/t/big.bin", "delete /work/t/link"], files.Changes);
    }

    [TestMethod]
    [DataRow(true, " Deletion is disabled!")]
    [DataRow(false, "Deletion is disabled when a time")]
    public void Run_DeletionDisabled_SaysSoAndKeepsTheMarks(bool byOption, string expected)
    {
        GduTuiOptions options = new() { DeletionIsDisabled = byOption, DeletionIsDisabledByTimeFilter = !byOption };
        SessionDriver driver = Delete(SessionDriver.Showing(options, "/work/t").Type("  ")).FinishWork();

        Assert.Contains(expected, driver.All(110, 24));
        Assert.HasCount(2, driver.Session.Browser.MarkedItems);
        Assert.IsEmpty(files.Changes);
    }

    [TestMethod]
    [DataRow("Delete", false)]
    [DataRow("Delete", true)]
    [DataRow("Empty", false)]
    [DataRow("Empty", true)]
    public void Run_SideEffectsRefused_ChangesNothingAndSaysWhy(string mode, bool inParallel)
    {
        SessionDriver driver = SessionDriver.Showing(new GduTuiOptions { DeletesInParallel = inParallel }, "/work/t").Type("j ").Type("gI").Type("g ");
        using SideEffectRefusalScope refusing = SideEffectGate.StartRefusing();

        Yes(Run(driver, Enum.Parse<DeletionMode>(mode))).FinishWork();

        Assert.IsEmpty(files.Changes);
        Assert.HasCount(2, driver.Session.Browser.MarkedItems);
        Assert.Contains("writing the file", refusing.FirstRefusal!);
        Assert.Contains("Can't ", driver.All(150, 24));
    }

    [TestMethod]
    public void Run_RefusedFromTheSecondItemOn_DeletesOnlyTheFirst()
    {
        SessionDriver driver = Delete(SessionDriver.Showing(null, "/work/t").Type("   "));
        SideEffectRefusalScope? refusing = null;
        files.AfterChange = () => refusing ??= SideEffectGate.StartRefusing();

        Yes(driver).FinishWork();
        refusing!.Dispose();

        Assert.AreSequenceEqual(["delete /work/t/big.bin"], files.Changes);
        Assert.HasCount(2, driver.Session.Browser.MarkedItems);
    }

    private static SessionDriver Yes(SessionDriver driver) => driver.Type("l").Press(KeyKind.Enter);

    private SessionDriver Delete(SessionDriver driver) => Run(driver, DeletionMode.Delete);

    private SessionDriver Run(SessionDriver driver, DeletionMode mode)
    {
        new DeletionAction(mode, files).Run(driver.Session);
        return driver;
    }
}
