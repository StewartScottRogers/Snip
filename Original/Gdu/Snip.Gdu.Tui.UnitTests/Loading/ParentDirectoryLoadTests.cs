using Snip.Gdu.Scanner;
using Snip.Gdu.Tui.Actions.Deletion;
using Snip.Gdu.Tui.Input;

namespace Snip.Gdu.Tui.Loading;

/// <summary><c>browse-parent-dirs</c> on <see cref="FixtureTree"/>, with /work listed as a directory and /work/t scanned.</summary>
[TestClass]
public sealed class ParentDirectoryLoadTests
{
    private readonly FixtureTree disk = new();
    private readonly FakeDeletionFiles files = new();
    private readonly List<string> scanned = [];

    public ParentDirectoryLoadTests()
    {
        disk.Add("/", ScanEntryKind.Directory, 0);
        disk.Add("/work", ScanEntryKind.Directory, 0);
        files.Entries["/work"] = DiskEntryKind.Directory;
    }

    [TestMethod]
    [DataRow("h")]
    [DataRow("Left")]
    public void Press_UpAtTheTop_ScansAndListsTheDirectoryAbove(string key)
    {
        SessionDriver driver = Showing("/work/t");

        Up(driver, key);

        Assert.AreSequenceEqual(["/work"], scanned);
        Assert.Contains(" --- /work ---", driver.Rows()[1]);
        Assert.EndsWith("▏/t", driver.Rows()[2]);
        Assert.IsTrue(driver.Session.Browser.IsAtTop);
        Assert.AreEqual(0, driver.Session.Browser.SelectedRow);
    }

    [TestMethod]
    public void Press_UpWithoutTheSetting_DoesNothing()
    {
        SessionDriver driver = Showing("/work/t", browses: false);

        Up(driver, "h");

        Assert.IsEmpty(scanned);
        Assert.AreEqual("/work/t", driver.Session.Browser.CurrentPath);
    }

    [TestMethod]
    public void Press_UpBelowTheTop_GoesToTheParentWithoutScanning()
    {
        SessionDriver driver = Showing("/work/t").Type("jl");

        Up(driver, "h");

        Assert.IsEmpty(scanned);
        Assert.AreEqual("/work/t", driver.Session.Browser.CurrentPath);
    }

    [TestMethod]
    [DataRow("/")]
    public void Press_UpAtTheRootOfTheFileSystem_DoesNothing(string root)
    {
        SessionDriver driver = Showing(root);

        Up(driver, "h");

        Assert.IsEmpty(scanned);
    }

    [TestMethod]
    public void Press_UpOverSeveralRoots_DoesNothing()
    {
        SessionDriver driver = Showing("/work/t", "/work/u");

        Up(driver, "h");

        Assert.IsEmpty(scanned);
    }

    [TestMethod]
    public void Press_UpBeforeThereIsATree_DoesNothing()
    {
        SessionDriver driver = new(Options(browses: true));

        Up(driver, "h");

        Assert.IsEmpty(scanned);
    }

    [TestMethod]
    public void Press_UpWhereTheDirectoryAboveCannotBeScanned_ShowsTheErrorAndKeepsTheTree()
    {
        SessionDriver driver = Showing("/work/t", parentIsGone: true);

        Up(driver, "h");

        Assert.Contains("ok", driver.All(rows: 30));
        Assert.AreEqual("/work/t", driver.Session.Browser.CurrentPath);
    }

    /// <summary>The scanned root is then the parent, so the directory that was the root can be deleted, and the parent cannot.</summary>
    [TestMethod]
    public void Press_DeleteTheFormerRoot_DeletesItAndNothingBesideIt()
    {
        SessionDriver driver = Showing("/work/t");
        Up(driver, "h");

        Delete(driver);

        Assert.DoesNotContain("delete /work/u", string.Join('\n', files.Changes));
        Assert.Contains("delete /work/t", files.Changes);
        Assert.IsFalse(files.Entries.ContainsKey("/work/t"));
        Assert.IsTrue(files.Entries.ContainsKey("/work/u/x"));
    }

    /// <summary>gdu keeps the marks over the new scan, so the deletion keys then act on nothing, not on the selected item.</summary>
    [TestMethod]
    public void Press_DeleteAfterGoingUpWithAMark_DeletesNothing()
    {
        SessionDriver driver = Showing("/work/t").Type(" ");
        Up(driver, "h");

        new DeletionAction(DeletionMode.Delete, files).Run(driver.Session);
        driver.FinishWork();

        Assert.Contains("Selected items: 1 ", driver.All());
        Assert.DoesNotContain("Are you sure", driver.All(rows: 30));
        Assert.IsEmpty(files.Changes);
    }

    private static GduTuiOptions Options(bool browses) => new() { BrowsesAboveRoot = browses, DirectorySeparator = '/' };

    private static void Up(SessionDriver driver, string key)
    {
        if (key == "h")
        {
            driver.Type("h");
        }
        else
        {
            driver.Press(KeyKind.Left);
        }

        driver.FinishWork();
    }

    private void Delete(SessionDriver driver)
    {
        new DeletionAction(DeletionMode.Delete, files).Run(driver.Session);
        driver.Type("l").Press(KeyKind.Enter).FinishWork();
    }

    private SessionDriver Showing(string path, bool browses = true, bool parentIsGone = false)
    {
        SessionDriver driver = new(Options(browses));
        driver.Session.NewScan = paths =>
        {
            scanned.AddRange(paths);
            return parentIsGone
                ? new ScanTreeLoad(filter => disk.ScanWith(filter, "/gone"), IncludeEverythingScanFilter.Instance, paths)
                : disk.NewScans(IncludeEverythingScanFilter.Instance)(paths);
        };
        driver.Session.List(new TreeLoadResult(disk.ScanWith(IncludeEverythingScanFilter.Instance, path).Root, null));
        return driver;
    }

    private SessionDriver Showing(string first, string second)
    {
        SessionDriver driver = Showing(first);
        driver.Session.List(new TreeLoadResult(disk.ScanWith(IncludeEverythingScanFilter.Instance, first, second).Root, null));
        return driver;
    }
}
