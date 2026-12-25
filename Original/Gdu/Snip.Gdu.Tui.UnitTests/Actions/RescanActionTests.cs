using Snip.Gdu.Analysis;
using Snip.Gdu.Scanner;
using Snip.Gdu.Tui.Actions.Deletion;
using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Listing;
using Snip.Gdu.Tui.Loading;
using Snip.UnixPaths;

namespace Snip.Gdu.Tui.Actions;

[TestClass]
public sealed class RescanActionTests
{
    private readonly FixtureTree disk = new();
    private readonly List<IReadOnlyList<string>> scanned = [];

    [TestMethod]
    public void Run_WithMarkedItems_UnmarksThemSoThatNoMarkIsOnTheOldListing()
    {
        SessionDriver driver = Showing("/work/t").Type("  ");

        driver.Type("r").FinishWork();

        Assert.IsEmpty(driver.Session.Browser.MarkedItems);
        Assert.StartsWith(" Total disk usage: ", driver.Rows()[^1]);
    }

    [TestMethod]
    public void Run_ContentOfADirectoryChanged_ListsItAndCorrectsTheTotalsAbove()
    {
        SessionDriver driver = Showing("/work/t").Type("jlj");
        disk.Add("/work/t/a/new.txt", ScanEntryKind.RegularFile, 20000);
        disk.Remove("/work/t/a/b/two.json");

        driver.Type("r").FinishWork();
        string[] rescanned = driver.Rows();
        string[] above = driver.Type("h").Rows();

        Assert.AreSequenceEqual(["/work/t/a"], scanned.Single());
        Assert.AreEqual(" --- /work/t/a ---", rescanned[1]);
        Assert.AreSequenceEqual(
            [
                "                       /..",
                "   19.5 KiB █████████▌▏new.txt",
                "     1000 B ▍         ▏one.txt",
                "e       0 B           ▏/b",
            ],
            rescanned[2..6]);
        Assert.AreEqual(" Total disk usage: 20.5 KiB Apparent size: 21.0 KiB Items: 3 Sorting by: size desc", rescanned[^1]);
        Assert.Contains("   20.5 KiB ██▎       ▏/a", above);
        Assert.StartsWith(" Total disk usage: 88.9 KiB Apparent size: 89.9 KiB Items: 7 ", above[^1]);
    }

    [TestMethod]
    public void Run_AtTheRoot_ListsTheNewTreeWithTheFirstRowSelected()
    {
        SessionDriver driver = Showing("/work/t").Type("jj");
        disk.Add("/work/t/zz.bin", ScanEntryKind.RegularFile, 100000);

        driver.Type("r").FinishWork();

        Assert.AreEqual("zz.bin", driver.Session.Browser.SelectedItem!.Name);
        Assert.StartsWith(" Total disk usage: 171.9 KiB ", driver.Rows()[^1]);
        Assert.AreEqual("/work/t", driver.Session.Browser.CurrentPath);
    }

    // As gdu does (measured): what a stopped scan found replaces the old listing, and the totals above follow.
    [TestMethod]
    public void Run_StoppedByEscape_KeepsWhatWasFoundInPlaceOfTheOldListing()
    {
        SessionDriver driver = Showing("/work/t").Type("jl");
        disk.OnReadDirectory = path =>
        {
            if (path == "/work/t/a/b")
            {
                driver.Press(KeyKind.Escape);
            }
        };

        driver.Type("r").FinishWork();
        string[] rescanned = driver.Rows();
        string[] above = driver.Type("h").Rows();

        Assert.AreSequenceEqual(["     1000 B ██████████▏one.txt", "        0 B           ▏/b"], rescanned[3..5]);
        Assert.StartsWith(" Total disk usage: 1000 B Apparent size: 1.5 KiB Items: 2 ", rescanned[^1]);
        Assert.Contains("     1000 B           ▏/a", above);
        Assert.StartsWith(" Total disk usage: 69.3 KiB ", above[^1]);
    }

    [TestMethod]
    public void Run_UntilTheScanEnds_ShowsItsProgressOverTheOldTreeAndTakesNoOtherKey()
    {
        SessionDriver driver = Showing("/work/t").Type("jl");

        string during = driver.Type("rrnj").All();
        long usageMeanwhile = driver.Session.Browser.Current!.Parent!.DiskUsage;
        driver.FinishWork();

        Assert.Contains(" Scanning... ", during);
        Assert.AreEqual(76009, usageMeanwhile);
        Assert.HasCount(1, scanned);
        Assert.AreEqual("size", driver.Session.Browser.SortName);
        Assert.AreEqual(0, driver.Session.Browser.SelectedRow);
        Assert.DoesNotContain(" Scanning... ", driver.All());
    }

    [TestMethod]
    public void Run_DirectoryThatIsGone_IsOneThatCouldNotBeRead()
    {
        SessionDriver driver = Showing("/work/t").Type("jl");
        disk.Remove("/work/t/a");

        driver.Type("r").FinishWork();
        string[] rescanned = driver.Rows();
        string[] above = driver.Type("h").Rows();

        Assert.AreEqual("                       /..", rescanned[2]);
        Assert.AreEqual(string.Empty, rescanned[3]);
        Assert.AreEqual(" Total disk usage: 0 B Apparent size: 0 B Items: 0 Sorting by: size desc", rescanned[^1]);
        Assert.Contains("!       0 B           ▏/a", above);
    }

    [TestMethod]
    public void Run_DirectoryThatIsAFileByNow_IsOneThatCouldNotBeRead()
    {
        SessionDriver driver = Showing("/work/t").Type("jl");
        disk.Remove("/work/t/a");
        disk.Add("/work/t/a", ScanEntryKind.RegularFile, 4321);

        driver.Type("r").FinishWork().Type("h");

        Assert.Contains("!       0 B           ▏/a", driver.Rows());
    }

    [TestMethod]
    public void Run_RootThatIsGoneAndComesBack_IsListedAgain()
    {
        SessionDriver driver = Showing("/work/u");
        disk.Remove("/work/u");
        driver.Type("r").FinishWork();
        int rowsWhileGone = driver.Session.Browser.Rows.Count;
        disk.Add("/work/u", ScanEntryKind.Directory, 0);
        disk.Add("/work/u/back", ScanEntryKind.RegularFile, 5);

        driver.Type("r").FinishWork();

        Assert.AreEqual(0, rowsWhileGone);
        Assert.AreEqual("back", driver.Session.Browser.SelectedItem!.Name);
    }

    [TestMethod]
    public void Run_OverSeveralRoots_ScansEachByName()
    {
        SessionDriver driver = Showing("/work/u", "/work/t");
        disk.Add("/work/u/more", ScanEntryKind.RegularFile, 100000);

        string during = driver.Type("r").All();
        driver.FinishWork();

        Assert.AreSequenceEqual(["/work/t", "/work/u"], scanned.Single());
        Assert.Contains(" Scanning 1/2... ", during);
        Assert.AreEqual(" --- (multiple) ---", driver.Rows()[1]);
        Assert.AreEqual("/work/u", driver.Session.Browser.SelectedItem!.FullPath);
    }

    [TestMethod]
    public void Run_InOneOfSeveralRoots_ScansOnlyThatOneAndKeepsItsPath()
    {
        SessionDriver driver = Showing("/work/u", "/work/t").Type("jl");
        disk.Add("/work/u/more", ScanEntryKind.RegularFile, 100000);
        disk.Add("/work/t/unseen", ScanEntryKind.RegularFile, 100000);

        driver.Type("r").FinishWork().Type("h");

        Assert.AreSequenceEqual(["/work/u"], scanned.Single());
        Assert.StartsWith("   97.7 KiB █████▌    ▏/work/u", driver.Rows()[2]);
        Assert.StartsWith(" Total disk usage: 171.9 KiB ", driver.Rows()[^1]);
    }

    [TestMethod]
    public void Run_FileLinkedInsideAndOutsideTheDirectory_CountsItOnce()
    {
        disk.AddHardLink("/work/t/first", 3000, inode: 9);
        disk.AddHardLink("/work/t/a/second", 3000, inode: 9);
        SessionDriver driver = Showing("/work/t");
        long before = driver.Session.Browser.Current!.DiskUsage;

        driver.Type("jl");
        string opened = driver.Session.Browser.CurrentPath;
        driver.Type("r").FinishWork();
        long inDirectory = driver.Session.Browser.Current!.DiskUsage;
        driver.Type("h");

        Assert.AreEqual("/work/t/a", opened);
        Assert.AreEqual(79009, before);
        Assert.AreEqual(6000, inDirectory);
        Assert.AreEqual(before, driver.Session.Browser.Current!.DiskUsage);
    }

    [TestMethod]
    public void Run_KeepsTheOrderTheColumnsAndTheIgnoredRow()
    {
        SessionDriver driver = Showing("/work/t").Type("ncI");
        string[] before = driver.Rows();

        driver.Type("r").FinishWork();

        Assert.AreSequenceEqual(before, driver.Rows());
        Assert.AreEqual("name", driver.Session.Browser.SortName);
        Assert.IsTrue(driver.Session.Browser.Rows[0].IsIgnored);
        Assert.AreEqual(0, driver.Session.Browser.SelectedRow);
    }

    [TestMethod]
    public void Run_ScanThatLeavesOutFiles_AddsTheTreeUpAsOne()
    {
        SessionDriver driver = Showing(new NoFiles(), "/work/t").Type("jl");

        driver.Type("r").FinishWork();

        // A directory of nothing but empty directories counts as one item.
        Assert.AreEqual(1, driver.Session.Browser.Current!.ItemCount);
        Assert.AreEqual(1, driver.Session.Browser.Current!.Parent!.ItemCount);
    }

    [TestMethod]
    public void Run_PathThatIsNotUtf8_IsScannedByItsBytesAndStillNotDeletable()
    {
        string name = PathBytes.TextOf([(byte)'n', 0xFF]);
        disk.Add($"/work/u/{name}", ScanEntryKind.Directory, 0);
        disk.Add($"/work/u/{name}/f", ScanEntryKind.RegularFile, 70);
        SessionDriver driver = Showing("/work/u").Type("l");

        driver.Type("r").FinishWork();
        DeletionTarget? target = DeletionTarget.Of(driver.Type("j").Session.Browser.SelectedItem!, isWindows: false, out string? refusal);

        Assert.AreSequenceEqual([$"/work/u/{name}"], scanned.Single());
        Assert.AreEqual(name, driver.Session.Browser.Current!.Name);
        Assert.IsNull(target);
        Assert.AreEqual(DeletionTarget.BytesRefusal, refusal);
    }

    [TestMethod]
    public void Run_ScanThatGivesNoTree_ShowsWhyAndKeepsTheListing()
    {
        GduTuiOptions options = new() { NewScan = paths => new ScanTreeLoad(filter => disk.ScanWith(filter, "/nosuch"), IncludeEverythingScanFilter.Instance, paths) };
        SessionDriver driver = SessionDriver.Showing(options, "/work/t");

        driver.Type("r").FinishWork();

        Assert.Contains("ok", driver.All(rows: 20));
        Assert.HasCount(4, driver.Session.Browser.Rows);
    }

    // As gdu does (measured): the database holds the whole root's scan, so a part of it is not scanned alone.
    [TestMethod]
    public void Run_InASubdirectoryWithADatabase_ScansTheWholeRootAndListsItsTop()
    {
        GduTuiOptions options = new() { NewScan = Scans(IncludeEverythingScanFilter.Instance), Database = new TuiDatabase(_ => null, disk) };
        SessionDriver driver = SessionDriver.Showing(options, "/work/t").Type("jl");
        disk.Add("/work/t/zz.bin", ScanEntryKind.RegularFile, 100000);

        driver.Type("r").FinishWork();
        string path = driver.Session.Browser.CurrentPath;
        driver.Type("h");

        Assert.AreSequenceEqual(["/work/t"], scanned.Single());
        Assert.AreEqual("/work/t", path);
        Assert.AreEqual("zz.bin", driver.Session.Browser.SelectedItem!.Name);
    }

    [TestMethod]
    public void Run_ScanIsStopped_IsStoredAsStopped()
    {
        List<bool> stored = [];
        ScanOutcome Store(Func<ScanOutcome> scan, Func<bool> isStopped)
        {
            ScanOutcome outcome = scan();
            stored.Add(isStopped());
            return outcome;
        }

        GduTuiOptions options = new()
        {
            NewScan = paths => new ScanTreeLoad(filter => disk.ScanAgainWith(filter, paths), IncludeEverythingScanFilter.Instance, paths, Store),
        };
        SessionDriver driver = SessionDriver.Showing(options, "/work/t").Type("r").FinishWork();
        disk.OnReadDirectory = _ => driver.Press(KeyKind.Escape);

        driver.Type("r").FinishWork();

        Assert.AreSequenceEqual([false, true], stored);
    }

    [TestMethod]
    public void Run_NothingListed_DoesNothing()
    {
        SessionDriver driver = new(new GduTuiOptions { NewScan = Scans(IncludeEverythingScanFilter.Instance) });

        driver.Type("r");

        Assert.IsEmpty(scanned);
    }

    private SessionDriver Showing(params string[] paths) => Showing(IncludeEverythingScanFilter.Instance, paths);

    private SessionDriver Showing(IScanFilter filter, params string[] paths)
    {
        SessionDriver driver = new(new GduTuiOptions { NewScan = Scans(filter) });
        driver.Session.List(new TreeLoadResult(disk.ScanWith(filter, paths).Root, null));
        return driver;
    }

    private Func<IReadOnlyList<string>, ScanTreeLoad> Scans(IScanFilter filter) => paths =>
    {
        scanned.Add(paths);
        return disk.NewScans(filter)(paths);
    };

    private sealed class NoFiles : IScanFilter
    {
        public bool FiltersFiles => true;

        public bool IncludesDirectory(ScanEntry directory) => true;

        public bool IncludesFile(ScanEntry file) => false;
    }
}
