using Snip.Gdu.Scanner;
using Snip.Gdu.Tui.Actions.Deletion;
using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Loading;

namespace Snip.Gdu.Tui.Listing;

/// <summary><c>--collapse-path</c> on an in-memory disk: /work/c holds big (500 bytes) and x, which holds only y, which holds only z with f (100 bytes).</summary>
[TestClass]
public sealed class CollapsedPathTests
{
    private readonly FakeDeletionFiles files = new();

    [TestMethod]
    public void Show_AChainOfSingleDirectories_IsOneRow()
    {
        SessionDriver driver = Showing("/work/c");

        string[] rows = driver.Rows();

        Assert.AreEqual("      500 B ████████▎ ▏big", rows[2]);
        Assert.AreEqual("      100 B █▌        ▏/x/y/z", rows[3]);
        Assert.AreEqual("z", driver.Type("j").Session.Browser.SelectedItem!.Name);
    }

    [TestMethod]
    public void Show_WithoutTheOption_ListsTheStartOfTheChain()
    {
        SessionDriver driver = Showing("/work/c", new GduTuiOptions { DirectorySeparator = '/' });

        Assert.EndsWith("▏/x", driver.Rows()[3]);
    }

    [TestMethod]
    [DataRow("Enter")]
    [DataRow("Right")]
    public void Press_OnACollapsedRow_ListsTheLastDirectory(string key)
    {
        SessionDriver driver = Showing("/work/c").Type("j").Press(Enum.Parse<KeyKind>(key));

        Assert.Contains(" --- /work/c/x/y/z ---", driver.Rows()[1]);
        Assert.EndsWith("/..", driver.Rows()[2]);
        Assert.EndsWith("▏f", driver.Rows()[3]);
    }

    [TestMethod]
    [DataRow("Left")]
    [DataRow("Enter")]
    public void Press_LeavingACollapsedDirectory_GoesBackOverTheChainAndSelectsIt(string key)
    {
        SessionDriver driver = Showing("/work/c").Type("jl").Press(Enum.Parse<KeyKind>(key));

        Assert.AreEqual("/work/c", driver.Session.Browser.CurrentPath);
        Assert.AreEqual(1, driver.Session.Browser.SelectedRow);
        Assert.IsTrue(driver.Session.Browser.IsAtTop);
    }

    /// <summary>gdu goes up one directory when no directory above holds more than one item.</summary>
    [TestMethod]
    public void Press_LeavingAChainThatStartsAtALoneTop_GoesUpOneDirectory()
    {
        SessionDriver driver = Showing("/work/s").Type("l");
        string opened = driver.Session.Browser.CurrentPath;

        driver.Type("h");
        string once = driver.Session.Browser.CurrentPath;
        driver.Type("h");

        Assert.AreEqual("/work/s/a/b", opened);
        Assert.AreEqual("/work/s/a", once);
        Assert.AreEqual("/work/s", driver.Session.Browser.CurrentPath);
    }

    [TestMethod]
    public void Show_SeveralRoots_NamesACollapsedRootByItsPathWithoutASeparatorBeforeIt()
    {
        SessionDriver driver = Showing("/work/s", "/work/c");

        Assert.Contains("▏/work/s/a/b", driver.All());
        Assert.DoesNotContain("//work", driver.All());
    }

    [TestMethod]
    public void Show_SeveralRoots_DoesNotDoubleTheSeparatorARootEndsWith()
    {
        SessionDriver driver = Showing("/x/", "/work/s");

        string all = driver.All();

        Assert.Contains("▏/x/y", all);
        Assert.DoesNotContain("//y", all);
    }

    /// <summary>gdu matches a filter against the start of a chain, not the names the row shows.</summary>
    [TestMethod]
    public void Press_NameFilter_MatchesTheStartOfTheChain()
    {
        SessionDriver start = Showing("/work/c").Type("/x");
        SessionDriver deeper = Showing("/work/c").Type("/z");

        Assert.Contains("▏/x/y/z", start.All());
        Assert.DoesNotContain("▏/x/y/z", deeper.All());
    }

    [TestMethod]
    public void Press_IgnoreACollapsedRow_LeavesTheStartOfTheChainOutOfTheTotals()
    {
        SessionDriver driver = Showing("/work/c").Type("jI");

        Assert.EndsWith("/x/y/z", driver.Rows()[3]);
        Assert.AreEqual(500, driver.Session.Browser.Totals.DiskUsage);
        Assert.AreEqual(1, driver.Session.Browser.Totals.ItemCount);
    }

    [TestMethod]
    public void Press_InfoOnTheParentRow_IsAboutTheDirectoryItLeadsTo()
    {
        SessionDriver driver = Showing("/work/c").Type("jli");

        Assert.Contains("Name: c ", driver.All(rows: 30));
    }

    [TestMethod]
    public void Press_CopyOnTheParentRow_CopiesThePathItLeadsTo()
    {
        SessionDriver driver = Showing("/work/c");
        driver.Fake.ChildProcesses.Programs["clip"] = "clip";

        driver.Type("jly");

        Assert.AreEqual("/work/c", driver.Fake.ChildProcesses.Requests.Single().Request.Input);
    }

    [TestMethod]
    [DataRow("delete", "delete /work/c/x/y/z/f, delete /work/c/x/y/z")]
    [DataRow("empty", "delete /work/c/x/y/z/f")]
    public void Press_DeleteOrEmptyOnACollapsedRow_ActsOnTheLastDirectoryAlone(string mode, string changes)
    {
        SessionDriver driver = Showing("/work/c").Type("j");

        Run(driver, mode);
        string question = driver.All(rows: 30);
        driver.Type("l").Press(KeyKind.Enter).FinishWork();

        Assert.Contains($"Are you sure you want to {mode}", question);
        Assert.Contains("\"z\"?", question);
        Assert.AreEqual(changes, string.Join(", ", files.Changes));
        Assert.IsTrue(files.Entries.ContainsKey("/work/c/x/y"));
    }

    [TestMethod]
    public void Press_DeleteAMarkedCollapsedRow_DeletesTheLastDirectoryAlone()
    {
        SessionDriver driver = Showing("/work/c").Type("j ");

        Run(driver, "delete").Type("l").Press(KeyKind.Enter).FinishWork();

        Assert.AreEqual("delete /work/c/x/y/z/f, delete /work/c/x/y/z", string.Join(", ", files.Changes));
    }

    [TestMethod]
    [DataRow("delete")]
    [DataRow("empty")]
    public void Press_DeleteOrEmptyOnTheParentRowOfACollapsedDirectory_DoesNothing(string mode)
    {
        SessionDriver driver = Showing("/work/c").Type("jl");

        Run(driver, mode).FinishWork();

        Assert.IsNull(driver.Session.Browser.SelectedItem);
        Assert.DoesNotContain("Are you sure", driver.All(rows: 30));
        Assert.IsEmpty(files.Changes);
    }

    private SessionDriver Showing(params string[] paths) => Showing(paths, new GduTuiOptions { CollapsePaths = true, DirectorySeparator = '/' });

    private SessionDriver Showing(string path, GduTuiOptions options) => Showing([path], options);

    private SessionDriver Showing(string[] paths, GduTuiOptions options)
    {
        FixtureTree disk = new();
        foreach (string directory in (string[])["/x/", "/x//y", "/work/c", "/work/c/x", "/work/c/x/y", "/work/c/x/y/z", "/work/s", "/work/s/a", "/work/s/a/b"])
        {
            Add(disk, directory, ScanEntryKind.Directory, 0);
        }

        Add(disk, "/work/c/big", ScanEntryKind.RegularFile, 500);
        Add(disk, "/work/c/x/y/z/f", ScanEntryKind.RegularFile, 100);
        Add(disk, "/work/s/a/b/g", ScanEntryKind.RegularFile, 1);

        SessionDriver driver = new(options);
        driver.Session.List(new TreeLoadResult(disk.ScanWith(IncludeEverythingScanFilter.Instance, paths).Root, null));
        return driver;
    }

    private void Add(FixtureTree disk, string path, ScanEntryKind kind, long size)
    {
        disk.Add(path, kind, size);
        files.Entries[path] = kind == ScanEntryKind.Directory ? DiskEntryKind.Directory : DiskEntryKind.File;
    }

    private SessionDriver Run(SessionDriver driver, string mode)
    {
        new DeletionAction(mode == "delete" ? DeletionMode.Delete : DeletionMode.Empty, files).Run(driver.Session);
        return driver;
    }
}
