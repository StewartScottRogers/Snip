using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Listing;
using Snip.Gdu.Tui.Loading;

namespace Snip.Gdu.Tui;

[TestClass]
public sealed class TuiSessionTests
{
    private static readonly GduTuiOptions Defaults = new();

    [TestMethod]
    public void Draw_ScannedDirectory_ShowsGdusListing()
    {
        string[] rows = SessionDriver.Showing(Defaults, "/work/t").Rows();

        Assert.AreSequenceEqual(
            [
                " gdu ~ Use arrow keys to navigate, press ? for help",
                " --- /work/t ---",
                "   68.4 KiB █████████▏▏big.bin",
                "    5.9 KiB ▋         ▏/a",
                "@       9 B           ▏link",
                "e       0 B           ▏/empty",
                "",
                "",
                "",
                " Total disk usage: 74.2 KiB Apparent size: 74.7 KiB Items: 7 Sorting by: size desc",
            ],
            rows);
    }

    [TestMethod]
    public void Press_EnterThenLeft_OpensTheDirectoryAndComesBackToIt()
    {
        SessionDriver driver = SessionDriver.Showing(Defaults, "/work/t").Type("j").Press(KeyKind.Enter);

        string[] inside = driver.Rows();
        driver.Press(KeyKind.Left);

        Assert.AreEqual(" --- /work/t/a ---", inside[1]);
        Assert.AreEqual("                       /..", inside[2]);
        Assert.AreEqual("    4.9 KiB ████████▎ ▏/b", inside[3]);
        Assert.AreEqual(" --- /work/t ---", driver.Rows()[1]);
        Assert.AreEqual(1, driver.Session.Browser.SelectedRow);
    }

    [TestMethod]
    public void Press_LeftTwoLevelsDown_SelectsTheDirectoryLeftBelowTheParentRow()
    {
        SessionDriver driver = SessionDriver.Showing(Defaults, "/work/t").Type("jljl");
        string inside = driver.Rows()[1];

        driver.Type("h");

        Assert.AreEqual(" --- /work/t/a/b ---", inside);
        Assert.AreEqual(" --- /work/t/a ---", driver.Rows()[1]);
        Assert.AreEqual(1, driver.Session.Browser.SelectedRow);
    }

    [TestMethod]
    public void Press_RightOnTheParentRow_StaysWhileEnterGoesUp()
    {
        SessionDriver driver = SessionDriver.Showing(Defaults, "/work/t").Type("jl").Type("l").Press(KeyKind.Right);
        string stayed = driver.Rows()[1];

        driver.Press(KeyKind.Enter);

        Assert.AreEqual(" --- /work/t/a ---", stayed);
        Assert.AreEqual(" --- /work/t ---", driver.Rows()[1]);
    }

    [TestMethod]
    public void Press_LeftAtTheTopOrEnterOnAFile_ChangesNothing()
    {
        SessionDriver driver = SessionDriver.Showing(Defaults, "/work/t").Type("h").Press(KeyKind.Enter);

        Assert.AreEqual(" --- /work/t ---", driver.Rows()[1]);
        Assert.AreEqual(0, driver.Session.Browser.SelectedRow);
    }

    [TestMethod]
    public void Press_KeysBeforeThereIsATree_ChangeNothing()
    {
        SessionDriver driver = new();

        driver.Type("lhjI").Press(KeyKind.Enter);

        Assert.AreEqual(" No items to display.", driver.Rows()[^1]);
    }

    [TestMethod]
    public void Press_ToggleKeys_ShowTheColumns()
    {
        SessionDriver driver = SessionDriver.Showing(Defaults, "/work/t").Type("cmB");

        Assert.AreEqual("   68.4 KiB ██████████▏     1 2026-05-05 10:20:30 big.bin", driver.Rows()[2]);
        Assert.IsTrue(driver.Type("a").Session.Browser.Columns.ShowApparentSize);
    }

    [TestMethod]
    [DataRow("n", "name asc")]
    [DataRow("nn", "name desc")]
    [DataRow("C", "itemCount asc")]
    [DataRow("M", "mtime asc")]
    [DataRow("s", "size asc")]
    public void Press_SortKeys_AscendFirstThenTurnAround(string keys, string expected)
    {
        SessionDriver driver = SessionDriver.Showing(Defaults, "/work/t").Type(keys);

        Assert.EndsWith("Sorting by: " + expected, driver.Rows()[^1]);
    }

    [TestMethod]
    public void Press_QuestionMark_ShowsTheHelpAndMarksWhatIsNotPorted()
    {
        SessionDriver driver = SessionDriver.Showing(Defaults, "/work/t").Type("?");

        string help = driver.All();

        Assert.Contains("═ gdu help ═", help);
        Assert.Contains("     up/down, k/j    Move cursor up/down   ", help);
        Assert.Contains(" a     Toggle between showing disk usage and apparent size  ", help);
        Assert.Contains(" d     Delete file or directory (not ported)", help);
    }

    [TestMethod]
    public void Press_WhileTheHelpIsOpen_ScrollsItUntilItIsClosed()
    {
        SessionDriver driver = SessionDriver.Showing(Defaults, "/work/t").Type("?");
        string first = driver.All(rows: 20);

        string last = driver.Type("G").All(rows: 20);
        bool isStillOpen = driver.Type("s").All(rows: 20).Contains("gdu help", StringComparison.Ordinal);
        string closed = driver.Press(KeyKind.Escape).All(rows: 20);

        Assert.DoesNotContain("Sort by mtime", first);
        Assert.Contains("Sort by mtime", last);
        Assert.IsTrue(isStillOpen);
        Assert.DoesNotContain("gdu help", closed);
        Assert.Contains("size desc", closed);
        Assert.IsNull(driver.Type("?q").Session.Outcome);
        Assert.DoesNotContain("gdu help", driver.Type("??").All());
    }

    [TestMethod]
    public void Press_KeyNotYetPorted_SaysSoForTwoSeconds()
    {
        SessionDriver driver = SessionDriver.Showing(Defaults, "/work/t").Type("d");

        string shown = driver.Rows()[0];
        driver.Clock.Advance(TimeSpan.FromSeconds(2));

        Assert.AreEqual(" Delete file or directory: not yet ported from gdu", shown);
        Assert.AreEqual(ListingView.HeaderText.TrimEnd(), driver.Rows()[0]);
        Assert.AreEqual(ListingView.HeaderText.TrimEnd(), driver.Type("x").Rows()[0]);
    }

    [TestMethod]
    public void Press_Q_QuitsAndPrintsThePathOnlyWhenUpperCase()
    {
        GduTuiOutcome? lower = SessionDriver.Showing(Defaults, "/work/t").Type("q").Session.Outcome;
        GduTuiOutcome? upper = SessionDriver.Showing(Defaults, "/work/t").Type("jlQ").Session.Outcome;

        Assert.AreEqual(new GduTuiOutcome { ClearsProgressIndicator = true }, lower);
        Assert.AreEqual(new GduTuiOutcome { ClearsProgressIndicator = true, PrintedPath = "/work/t/a" }, upper);
    }

    [TestMethod]
    public void Press_QAfterALongScan_AsksFirst()
    {
        SessionDriver driver = AfterScanOf(TimeSpan.FromSeconds(65));

        string asked = driver.Type("q").All(rows: 20);
        bool staysOnNo = driver.Press(KeyKind.Enter).Session.Outcome is null;
        driver.Type("Ql").Press(KeyKind.Enter);

        Assert.Contains("This scan took 1m5s and the results", asked);
        Assert.IsTrue(staysOnNo);
        Assert.AreEqual("/work/t", driver.Session.Outcome?.PrintedPath);
    }

    [TestMethod]
    public void Press_QInTheQuestion_IsNotAnAnswer()
    {
        SessionDriver driver = AfterScanOf(TimeSpan.FromSeconds(3)).Type("qq");

        Assert.IsNull(driver.Session.Outcome);
        Assert.DoesNotContain("really want", driver.Press(KeyKind.Escape).All());
    }

    [TestMethod]
    public void Press_QAfterALongScanWithoutConfirming_Quits()
    {
        SessionDriver driver = AfterScanOf(TimeSpan.FromMinutes(1), new GduTuiOptions { ConfirmQuit = false });

        Assert.IsNotNull(driver.Type("q").Session.Outcome);
    }

    [TestMethod]
    public void Press_QDuringALongScan_AsksWhetherToAbandonIt()
    {
        SessionDriver driver = new();
        driver.Session.StartScan(FixtureTree.Load("/work/t"));
        driver.Clock.Advance(TimeSpan.FromSeconds(4));

        string asked = driver.Type("q").All(rows: 20);

        Assert.Contains("A scan has been running for 4s.", asked);
        Assert.IsNull(driver.Type("q").Session.Outcome);
        Assert.IsNotNull(driver.Press(KeyKind.Interrupt).Session.Outcome);
    }

    [TestMethod]
    public void Press_EscapeDuringAScan_StopsItAndKeepsWhatWasFound()
    {
        SessionDriver driver = new();
        ScanTreeLoad scan = FixtureTree.Load("/work/t");
        driver.Session.StartScan(scan);

        string before = driver.Press(KeyKind.Tab).Type("s").All(rows: 20);
        string stopping = driver.Press(KeyKind.Escape, KeyKind.Escape).All(rows: 20);
        driver.Session.Finish(scan.Run());

        Assert.Contains(" Preview results found so far: not yet ported from gdu", before);
        Assert.Contains("─ Scanning... ─", before);
        Assert.Contains("─ Stopping scan... ─", stopping);
        Assert.AreEqual(" --- /work/t ---", driver.Rows()[1]);
        Assert.IsEmpty(driver.Session.Browser.Rows);
    }

    [TestMethod]
    public void Press_InterruptTwiceDuringAScan_StopsItThenQuits()
    {
        SessionDriver driver = new();
        driver.Session.StartScan(FixtureTree.Load("/work/t"));

        bool runsOn = driver.Press(KeyKind.Interrupt).Session.Outcome is null;

        Assert.IsTrue(runsOn);
        Assert.IsNotNull(driver.Press(KeyKind.Interrupt).Session.Outcome);
    }

    [TestMethod]
    public void Press_InterruptWithCtrlCQuits_QuitsAtOnce()
    {
        SessionDriver driver = new(new GduTuiOptions { InterruptQuits = true });
        driver.Session.StartScan(FixtureTree.Load("/work/t"));

        Assert.IsNotNull(driver.Press(KeyKind.Interrupt).Session.Outcome);
    }

    [TestMethod]
    public void Press_InterruptInTheListing_Quits() =>
        Assert.IsNotNull(SessionDriver.Showing(Defaults, "/work/t").Press(KeyKind.Interrupt).Session.Outcome);

    [TestMethod]
    public void Finish_WithAnError_ShowsItUntilOkAndLetsQQuit()
    {
        SessionDriver driver = new();
        driver.Session.Finish(new TreeLoadResult(null, "Error reading file: unexpected end of JSON input"));

        string shown = driver.All(100, 14);
        string after = driver.Type("x").Press(KeyKind.Enter).All(100, 14);
        driver.Session.Finish(new TreeLoadResult(null, "again"));

        Assert.Contains("║         end of JSON input         ║", shown);
        Assert.DoesNotContain("║", after);
        Assert.AreEqual(string.Empty, driver.Type("Q").Session.Outcome?.PrintedPath);
    }

    private static SessionDriver AfterScanOf(TimeSpan time, GduTuiOptions? options = null)
    {
        SessionDriver driver = new(options);
        ScanTreeLoad scan = FixtureTree.Load("/work/t");
        driver.Session.StartScan(scan);
        driver.Clock.Advance(time);
        driver.Session.Finish(scan.Run());
        return driver;
    }
}
