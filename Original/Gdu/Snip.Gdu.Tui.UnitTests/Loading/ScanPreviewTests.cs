using Snip.Gdu.Scanner;
using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Listing;

namespace Snip.Gdu.Tui.Loading;

[TestClass]
public sealed class ScanPreviewTests
{
    private const string Note = "  scanning… (preview, Tab to resume)";

    // Read once t's files and a are found: the scan is one directory short of its end.
    private const string LastDirectory = "/work/t/empty";

    [TestMethod]
    public void Press_TabDuringAScan_ListsWhatWasFoundSoFar()
    {
        string[] shown = [];
        SessionDriver driver = ScanWhile(new(), driver => shown = driver.Press(KeyKind.Tab).Rows(90, 8));

        Assert.AreSequenceEqual(
            [
                ListingView.HeaderText.TrimEnd(),
                " --- /work/t ---" + Note,
                "                       /..",
            ],
            shown[..3]);
        Assert.Contains("big.bin", shown[3]);
        Assert.Contains("/a", shown[4]);
        Assert.Contains("link", shown[5]);
        Assert.DoesNotContain("empty", string.Join('\n', shown));
        Assert.Contains("Items: 6 ", shown[7]);

        // The finished scan takes the preview's place.
        string final = driver.All();
        Assert.Contains("/empty", final);
        Assert.DoesNotContain("preview", final);
    }

    [TestMethod]
    [DataRow("Tab")]
    [DataRow("Escape")]
    [DataRow("Left")]
    public void Press_LeavingThePreview_ShowsTheProgressOverItAndScansOn(string key)
    {
        KeyKind leaving = Enum.Parse<KeyKind>(key);
        string back = string.Empty;
        SessionDriver driver = ScanWhile(new(), driver => back = driver.Press(KeyKind.Tab, leaving).All(rows: 24));

        Assert.Contains(" Scanning... ", back);
        Assert.Contains(Note, back);
        Assert.Contains("/empty", driver.All());
    }

    [TestMethod]
    public void Press_TheMovingKeys_BrowseThePreview()
    {
        List<string> paths = [];
        ScanWhile(new(), driver =>
        {
            driver.Press(KeyKind.Tab);

            // The /.. row of the top leads nowhere, by Enter and by the right arrow.
            driver.Press(KeyKind.Enter, KeyKind.Right);
            paths.Add(driver.Rows()[1]);

            // Down to a, into it, on to b, and back up twice.
            driver.Type("jjl");
            paths.Add(driver.Rows()[1]);
            driver.Type("j").Press(KeyKind.Enter);
            paths.Add(driver.Rows()[1]);
            driver.Type("h").Press(KeyKind.Left);
            paths.Add(driver.Rows()[1]);
        });

        Assert.AreSequenceEqual(
            [" --- /work/t ---" + Note, " --- /work/t/a ---" + Note, " --- /work/t/a/b ---" + Note, " --- /work/t ---" + Note],
            paths);
    }

    [TestMethod]
    public void Press_KeysThatChangeOrStartSomething_DoNothing()
    {
        string before = string.Empty;
        string after = string.Empty;
        SessionDriver driver = ScanWhile(new(), driver =>
        {
            before = driver.Press(KeyKind.Tab).Type("j").All();
            after = driver.Type("deDvobyp I/Tri Ex").Press(KeyKind.BackTab, KeyKind.Backspace).All();
        });

        Assert.AreEqual(before, after);
        Assert.IsEmpty(driver.Fake.ChildProcesses.Requests);
        Assert.IsEmpty(driver.Session.Browser.MarkedItems);
    }

    [TestMethod]
    public void Press_SortingAndColumns_StayForTheFinishedListing()
    {
        string[] sorted = [];
        SessionDriver driver = ScanWhile(new(), driver => sorted = driver.Press(KeyKind.Tab).Type("jnacBm").Rows(90, 8));

        Assert.Contains("/a", sorted[3]);
        Assert.Contains("big.bin", sorted[4]);
        Assert.Contains("Sorting by: name asc", sorted[7]);
        Assert.IsTrue(driver.Session.Browser.Columns is { ShowApparentSize: true, ShowItemCount: true, ShowRelativeSize: true, ShowModificationTime: true });
        Assert.Contains("Sorting by: name asc", driver.All());
    }

    [TestMethod]
    [DataRow("s")]
    [DataRow("C")]
    [DataRow("M")]
    public void Press_TheOtherSortKeys_SortThePreview(string key)
    {
        string footer = string.Empty;
        ScanWhile(new(), driver => footer = driver.Press(KeyKind.Tab).Type(key).Rows(90, 8)[7]);

        Assert.Contains(" asc", footer);
    }

    [TestMethod]
    public void Press_QuestionMark_ShowsTheHelpOverThePreview()
    {
        string help = string.Empty;
        string closed = string.Empty;
        ScanWhile(new(), driver =>
        {
            help = driver.Press(KeyKind.Tab).Type("?").All();
            closed = driver.Press(KeyKind.Escape).All();
        });

        Assert.Contains(" gdu help ", help);
        Assert.DoesNotContain(" gdu help ", closed);
        Assert.Contains(Note, closed);
    }

    [TestMethod]
    public void Press_UpperCaseQ_QuitsAndPrintsThePreviewsDirectory()
    {
        GduTuiOutcome? outcome = null;
        ScanWhile(new(), driver => outcome = driver.Press(KeyKind.Tab).Type("jjlQ").Session.Outcome);

        Assert.AreSequenceEqual(["/work/t/a"], outcome!.PrintedLines);
    }

    [TestMethod]
    public void Press_UpperCaseQ_WithNoPreview_PrintsTheListedPath()
    {
        GduTuiOutcome? outcome = null;
        ScanWhile(new(), driver => outcome = driver.Type("Q").Session.Outcome);

        Assert.AreSequenceEqual([string.Empty], outcome!.PrintedLines);
    }

    [TestMethod]
    public void Press_CtrlCInThePreview_StopsTheScanAndStaysThere()
    {
        string stopped = string.Empty;
        SessionDriver driver = ScanWhile(new(), driver => stopped = driver.Press(KeyKind.Tab, KeyKind.Interrupt).All());

        Assert.Contains(Note, stopped);
        Assert.IsNull(driver.Session.Outcome);
        Assert.IsFalse(driver.Session.StopScan());
    }

    [TestMethod]
    public void Press_TabBeforeAnythingIsScanned_LeavesTheProgress()
    {
        SessionDriver driver = new();
        driver.Session.Scan(Load(new FixtureTree(), ["/work/t"]), driver.Session.List);

        Assert.Contains(" Scanning... ", driver.Press(KeyKind.Tab).All());
        Assert.DoesNotContain("preview", driver.All());
    }

    [TestMethod]
    public void Press_TabOfAScanThatTellsNothing_LeavesTheProgress()
    {
        SessionDriver driver = new();
        driver.Session.Scan(FixtureTree.Load("/work/t"), driver.Session.List);

        Assert.Contains(" Scanning... ", driver.Press(KeyKind.Tab).All());
    }

    [TestMethod]
    public void Run_WithNoScan_DoesNothing()
    {
        SessionDriver driver = SessionDriver.Showing(null, "/work/t");
        string before = driver.All();

        new ScanPreviewAction().Run(driver.Session);

        Assert.AreEqual(before, driver.All());
    }

    [TestMethod]
    [DataRow("/work/t", LastDirectory, false)]
    [DataRow("/work/t/a", "/work/t/a/b", true)]
    public void Press_TabDuringARescan_HasTheParentRowUnlessTheTopIsScanned(string scanned, string readAt, bool hasParentRow)
    {
        SessionDriver driver = SessionDriver.Showing(null, "/work/t");
        FixtureTree disk = new();
        string shown = string.Empty;
        disk.OnReadDirectory = path =>
        {
            if (path == readAt)
            {
                shown = driver.Press(KeyKind.Tab).All();
            }
        };
        driver.Session.Scan(Load(disk, [scanned]), _ => { });
        driver.FinishWork();

        Assert.Contains(Note, shown);
        Assert.AreEqual(hasParentRow, shown.Contains("/..", StringComparison.Ordinal));
    }

    // Scans /work/t and does something with the UI while its last directory is read.
    private static SessionDriver ScanWhile(GduTuiOptions options, Action<SessionDriver> during)
    {
        SessionDriver driver = new(options);
        FixtureTree disk = new();
        disk.OnReadDirectory = path =>
        {
            if (path == LastDirectory)
            {
                during(driver);
            }
        };
        driver.Session.Scan(Load(disk, ["/work/t"]), driver.Session.List);
        return driver.FinishWork();
    }

    private static ScanTreeLoad Load(FixtureTree disk, string[] roots)
    {
        ScanFindings findings = new();
        ScanOptions options = new() { Sequential = true, Findings = findings };
        return new ScanTreeLoad(
            filter => new DirectoryScanner(disk, filter, options).ScanAsync(roots, CancellationToken.None).GetAwaiter().GetResult(),
            IncludeEverythingScanFilter.Instance,
            roots,
            findings: findings);
    }
}
