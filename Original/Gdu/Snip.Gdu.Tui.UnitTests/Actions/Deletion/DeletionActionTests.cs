using Snip.Gdu.Tui.Input;

namespace Snip.Gdu.Tui.Actions.Deletion;

[TestClass]
public sealed class DeletionActionTests
{
    private readonly FakeDeletionFiles files = new();

    [TestMethod]
    public void Run_Delete_AsksWithNoChosen()
    {
        SessionDriver driver = SessionDriver.Showing(null, "/work/t");

        Delete(driver);

        Assert.AreSequenceEqual(
            [
                "╔═════════════════════════════════════════╗",
                "║                                         ║",
                "║    Are you sure you want to delete      ║",
                "║               \"big.bin\"?                ║",
                "║                                         ║",
                "║    no     yes     don't ask me again    ║",
                "║                                         ║",
                "╚═════════════════════════════════════════╝",
            ],
            driver.Rows(columns: 100, rows: 16)[4..12].Select(row => row[28..]));
        driver.Press(KeyKind.Enter).FinishWork();
        Assert.IsEmpty(files.Changes);
        Assert.DoesNotContain("Are you sure", driver.All());
    }

    [TestMethod]
    [DataRow("Escape")]
    [DataRow("Enter")]
    public void Run_NotAnsweredYes_DeletesNothing(string answer)
    {
        SessionDriver driver = SessionDriver.Showing(null, "/work/t");

        Delete(driver).Press(Enum.Parse<KeyKind>(answer)).FinishWork();

        Assert.IsEmpty(files.Changes);
        Assert.StartsWith("   68.4 KiB", driver.Rows()[2]);
    }

    [TestMethod]
    public void Run_DeleteAnsweredYes_TakesTheItemOutOfTheListingAndTheTotals()
    {
        SessionDriver driver = SessionDriver.Showing(null, "/work/t").Type("j");

        Delete(driver).Type("l").Press(KeyKind.Enter);
        string during = driver.All(rows: 16);
        driver.FinishWork();

        Assert.Contains("Deleting a...", during);
        Assert.AreSequenceEqual(
            [
                "   68.4 KiB █████████▉▏big.bin",
                "@       9 B           ▏link",
                "e       0 B           ▏/empty",
                "",
            ],
            driver.Rows()[2..6]);
        Assert.Contains(" Total disk usage: 68.4 KiB Apparent size: 68.9 KiB Items: 3 ", driver.Rows()[^1]);
        Assert.AreEqual("link", driver.Session.Browser.SelectedItem!.Name);
        Assert.AreEqual(DiskEntryKind.Missing, files.KindOf("/work/t/a"));
    }

    [TestMethod]
    public void Run_DeleteTheLastRow_SelectsTheOneAbove()
    {
        SessionDriver driver = SessionDriver.Showing(null, "/work/t").Type("G");

        Delete(driver).Type("l").Press(KeyKind.Enter).FinishWork();

        Assert.AreEqual("link", driver.Session.Browser.SelectedItem!.Name);
    }

    [TestMethod]
    public void Run_EmptyDirectory_KeepsItWithNothingInIt()
    {
        SessionDriver driver = SessionDriver.Showing(null, "/work/t").Type("j");

        Empty(driver);
        string question = driver.All(rows: 16);
        driver.Type("l").Press(KeyKind.Enter);
        string during = driver.All(rows: 16);
        driver.FinishWork();

        Assert.Contains("Are you sure you want to empty \"a\"?", question);
        Assert.Contains("Emptying a...", during);
        Assert.Contains("        0 B           ▏/a", driver.Rows());
        Assert.Contains(" Items: 4 ", driver.Rows()[^1]);
        Assert.AreEqual(DiskEntryKind.Directory, files.KindOf("/work/t/a"));
    }

    [TestMethod]
    public void Run_EmptyFile_KeepsItWithNoBytes()
    {
        SessionDriver driver = SessionDriver.Showing(null, "/work/t");

        Empty(driver).Type("l").Press(KeyKind.Enter).FinishWork();

        Assert.AreSequenceEqual(["truncate /work/t/big.bin"], files.Changes);
        Assert.Contains("        0 B           ▏big.bin", driver.Rows());
        Assert.Contains(" Items: 7 ", driver.Rows()[^1]);
    }

    [TestMethod]
    public void Run_ItemThatCannotBeDeleted_ShowsWhyAndKeepsItListed()
    {
        files.Failures["/work/t/big.bin"] = "The process cannot access the file because it is being used by another process.";
        SessionDriver driver = SessionDriver.Showing(null, "/work/t");

        Delete(driver).Type("l").Press(KeyKind.Enter).FinishWork();

        // As gdu shows it, but for the width of the screen.
        Assert.AreSequenceEqual(
            [
                "╔═══════════════════════════════════╗",
                "║                                   ║",
                "║ Can't delete big.bin: RemoveAll   ║",
                "║   big.bin: The process cannot     ║",
                "║  access the file because it is    ║",
                "║  being used by another process.   ║",
                "║                                   ║",
                "║                ok                 ║",
                "║                                   ║",
                "╚═══════════════════════════════════╝",
            ],
            driver.Rows(columns: 100, rows: 16)[3..13].Select(row => row[31..]));
        Assert.StartsWith("   68.4 KiB", driver.Press(KeyKind.Enter).Rows()[2]);
    }

    [TestMethod]
    public void Run_DeleteScannedRoot_IsRefusedWithoutAsking()
    {
        SessionDriver driver = SessionDriver.Showing(null, "/work/t", "/work/u");

        Delete(driver);

        Assert.Contains("Can't delete t: a scanned root", driver.All(columns: 100, rows: 16));
    }

    [TestMethod]
    public void Run_AnsweredDontAskMeAgain_DeletesAndDoesNotAskForEitherKey()
    {
        SessionDriver driver = SessionDriver.Showing(null, "/work/t");

        Delete(driver).Press(KeyKind.Tab, KeyKind.Tab, KeyKind.Enter).FinishWork();
        Empty(driver).FinishWork();

        Assert.AreEqual("delete /work/t/big.bin", files.Changes[0]);
        Assert.AreEqual(DiskEntryKind.Missing, files.KindOf("/work/t/a/one.txt"));
        Assert.AreEqual(DiskEntryKind.Directory, files.KindOf("/work/t/a"));
    }

    [TestMethod]
    public void Run_DeletionDisabled_OnlySaysSo()
    {
        SessionDriver driver = SessionDriver.Showing(new GduTuiOptions { DeletionIsDisabled = true, DeletionIsDisabledByTimeFilter = true }, "/work/t");

        Delete(driver);

        Assert.AreEqual(" Deletion is disabled!", driver.Rows()[0]);
        Assert.DoesNotContain("═", driver.All());
    }

    [TestMethod]
    public void Run_UnderATimeFilter_SaysHowToAllowIt()
    {
        SessionDriver driver = SessionDriver.Showing(new GduTuiOptions { DeletionIsDisabledByTimeFilter = true }, "/work/t");

        Empty(driver);
        string shown = driver.All(columns: 100, rows: 16);
        driver.Type("q").Press(KeyKind.Enter);

        Assert.Contains("║ Deletion is disabled when a time  ║", shown);
        Assert.Contains("║  GDU_ALLOW_DELETE_WITH_FILTER=1   ║", shown);
        Assert.Contains("║                OK                 ║", shown);
        Assert.DoesNotContain("═", driver.All());
        Assert.IsNull(driver.Session.Outcome);
    }

    [TestMethod]
    public void Run_NothingSelected_DoesNothing()
    {
        SessionDriver onParentRow = SessionDriver.Showing(new GduTuiOptions { DeletionIsDisabled = true }, "/work/t").Type("jl");
        SessionDriver beforeATree = new();

        Delete(onParentRow);
        Delete(beforeATree);

        Assert.DoesNotContain("disabled", onParentRow.All());
        Assert.DoesNotContain("═", beforeATree.All());
    }

    [TestMethod]
    public void Press_WhileDeleting_KeepsKeysFromTheListing()
    {
        SessionDriver driver = Deleting().Type("j?s").Press(KeyKind.Escape);

        Assert.AreEqual(0, driver.Session.Browser.SelectedRow);
        Assert.Contains("Deleting big.bin...", driver.All());
        Assert.DoesNotContain("gdu help", driver.All());
        Assert.IsNotNull(driver.Press(KeyKind.Interrupt).Session.Outcome);
    }

    [TestMethod]
    public void Press_QWhileDeletingAnsweredWhenDone_QuitsOnceItIsDone()
    {
        SessionDriver driver = Deleting().Type("Q");
        string question = driver.All();

        driver.Press(KeyKind.Enter);
        string message = driver.Rows()[0];
        bool hasQuitEarly = driver.Session.Outcome is not null;
        driver.FinishWork();

        Assert.Contains("║         A deletion is still running.         ║", question);
        Assert.Contains("║ Quitting now leaves it undone, half removed. ║", question);
        Assert.Contains("║    quit when done     quit now     cancel    ║", question);
        Assert.AreEqual(" Quitting once the deletions are done", message);
        Assert.IsFalse(hasQuitEarly);
        Assert.AreSequenceEqual(["/work/t"], driver.Session.Outcome!.PrintedLines);
    }

    [TestMethod]
    public void Press_QWhileDeletingAnsweredWhenDoneAfterItEnded_QuitsAtOnce()
    {
        SessionDriver driver = Deleting().Type("q").FinishWork();

        driver.Press(KeyKind.Enter);

        Assert.IsNotNull(driver.Session.Outcome);
    }

    [TestMethod]
    public void Press_QWhileDeletingAnsweredNowOrCancel_QuitsAtOnceOrGoesOn()
    {
        SessionDriver cancelled = Deleting().Type("qll").Press(KeyKind.Enter).FinishWork();
        SessionDriver quitNow = Deleting().Type("ql").Press(KeyKind.Enter);

        Assert.IsNull(cancelled.Session.Outcome);
        Assert.IsNotNull(quitNow.Session.Outcome);
    }

    [TestMethod]
    public void Press_QAfterDeletionsEnded_QuitsWithoutAsking()
    {
        SessionDriver driver = Deleting().FinishWork();
        Delete(driver).Type("l").Press(KeyKind.Enter).FinishWork();

        Assert.IsNotNull(driver.Type("q").Session.Outcome);
    }

    [TestMethod]
    public void Find_DeletionKeys_ArePorted()
    {
        Assert.IsInstanceOfType<DeletionAction>(KeyActionCatalogue.Find('d'));
        Assert.IsInstanceOfType<DeletionAction>(KeyActionCatalogue.Find('e'));
    }

    private SessionDriver Deleting() => Delete(SessionDriver.Showing(null, "/work/t")).Type("l").Press(KeyKind.Enter);

    private SessionDriver Delete(SessionDriver driver) => Run(driver, DeletionMode.Delete);

    private SessionDriver Empty(SessionDriver driver) => Run(driver, DeletionMode.Empty);

    private SessionDriver Run(SessionDriver driver, DeletionMode mode)
    {
        new DeletionAction(mode, files).Run(driver.Session);
        return driver;
    }
}
