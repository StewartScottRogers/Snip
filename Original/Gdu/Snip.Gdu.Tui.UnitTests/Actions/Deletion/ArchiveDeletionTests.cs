using Snip.Gdu.Scanner;
using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Loading;
using Snip.SideEffects;

namespace Snip.Gdu.Tui.Actions.Deletion;

/// <summary>
/// Deleting and emptying around a browsed archive on the real disk, in a temporary directory that is compared byte for byte: nothing an
/// archive holds may ever lead to a file.
/// </summary>
[TestClass]
public sealed class ArchiveDeletionTests : IDisposable
{
    private const string Refusal = "Deletion is not supported in archives";

    private readonly TemporaryArchiveTree tree = new();

    public void Dispose() => tree.Dispose();

    [TestMethod]
    [DataRow("d", false)]
    [DataRow("e", false)]
    [DataRow("d", true)]
    [DataRow("e", true)]
    public void Run_EveryItemInTheArchive_IsRefusedAndTouchesNothing(string key, bool isReplacedByADirectory)
    {
        SessionDriver driver = Showing(new GduTuiOptions { DeletesInParallel = true });
        Open(driver, "a.zip");
        if (isReplacedByADirectory)
        {
            tree.ReplaceArchiveWithADirectory();
        }

        string before = tree.Snapshot();
        int refused = RefuseEveryRow(driver, key);
        Open(driver, "d");
        refused += RefuseEveryRow(driver, key);
        Open(driver, "deeper");
        refused += RefuseEveryRow(driver, key);

        Assert.IsGreaterThan(8, refused);
        Assert.AreEqual(before, tree.Snapshot());
    }

    [TestMethod]
    [DataRow("d")]
    [DataRow("e")]
    public void Run_EveryItemInTheArchiveMarked_IsRefusedAndTouchesNothing(string key)
    {
        SessionDriver driver = Showing();
        Open(driver, "a.zip");
        int items = driver.Session.Browser.Rows.Count - 1;
        driver.Type("j" + new string(' ', items));
        string before = tree.Snapshot();

        Assert.HasCount(items, driver.Session.Browser.MarkedItems);
        AssertRefused(driver, key);
        Assert.AreEqual(before, tree.Snapshot());
    }

    /// <summary>gdu tells it before it says that deleting is turned off.</summary>
    [TestMethod]
    public void Run_DeletionDisabled_StillGivesTheArchivesAnswer()
    {
        SessionDriver driver = Showing(new GduTuiOptions { DeletionIsDisabled = true });
        Open(driver, "a.zip");

        AssertRefused(driver, "d");
    }

    [TestMethod]
    public void Run_ArchiveGoneWhileItIsListed_RefusesItsItemsAndThenDeletesNothingElse()
    {
        SessionDriver driver = Showing();
        Open(driver, "a.zip");
        File.Delete(tree.Archive);
        string before = tree.Snapshot();

        AssertRefused(driver, "d");
        driver.Type("h");
        Assert.AreEqual("a.zip", driver.Session.Browser.SelectedItem!.Name);
        driver.Type("dl").Press(KeyKind.Enter).FinishWork();

        Assert.DoesNotContain("a.zip", driver.All());
        Assert.AreEqual(before, tree.Snapshot());
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void Run_DeleteTheArchiveItself_DeletesThatFileAlone(bool inParallel)
    {
        SessionDriver driver = Showing(new GduTuiOptions { DeletesInParallel = inParallel });
        string[] before = tree.Snapshot().Split('\n');
        Select(driver, "a.zip");

        driver.Type("dl").Press(KeyKind.Enter).FinishWork();

        Assert.IsFalse(File.Exists(tree.Archive));
        Assert.AreSequenceEqual(before.Where(line => !line.StartsWith(tree.Archive, StringComparison.Ordinal)), tree.Snapshot().Split('\n'));
    }

    [TestMethod]
    public void Run_DeleteTheArchiveMarkedWithAFile_DeletesThoseTwo()
    {
        SessionDriver driver = Showing();
        string[] before = tree.Snapshot().Split('\n');
        Mark(driver, "a.zip", "plain");

        driver.Type("dl").Press(KeyKind.Enter).FinishWork();

        string[] gone = [tree.Archive + " ", tree.PathOf("root/plain") + " "];
        Assert.AreSequenceEqual(before.Where(line => !gone.Any(line.StartsWith)), tree.Snapshot().Split('\n'));
    }

    [TestMethod]
    public void Run_EmptyTheArchiveMarkedWithAFile_RefusesBoth()
    {
        SessionDriver driver = Showing();
        string before = tree.Snapshot();
        Mark(driver, "a.zip", "plain");

        driver.Type("e");
        string refusal = Text(driver);
        driver.Press(KeyKind.Enter).FinishWork();

        Assert.Contains("Can't empty a.zip: items inside a browsed archive cannot be changed", refusal);
        Assert.AreEqual(before, tree.Snapshot());
    }

    [TestMethod]
    public void Run_EmptyTheDirectoryThatHoldsTheArchive_DeletesItAsAFile()
    {
        SessionDriver driver = new();
        driver.Session.List(new TreeLoadResult(TemporaryArchiveTree.Scan(IncludeEverythingScanFilter.Instance, [Path.GetDirectoryName(tree.PathOf("root"))!]).Root, null));
        Select(driver, "root");

        driver.Type("el").Press(KeyKind.Enter).FinishWork();

        Assert.IsEmpty(Directory.GetFileSystemEntries(tree.PathOf("root")));
        Assert.AreEqual("the real plain", File.ReadAllText(tree.PathOf("plain")));
        Assert.AreEqual("the real out/precious", File.ReadAllText(tree.PathOf("out/precious")));
    }

    [TestMethod]
    public void Run_SideEffectsRefused_LeavesTheArchive()
    {
        SessionDriver driver = Showing();
        string before = tree.Snapshot();
        Select(driver, "a.zip");

        using (SideEffectGate.StartRefusing())
        {
            driver.Type("dl").Press(KeyKind.Enter).FinishWork();
        }

        Assert.Contains("Can't delete a.zip", Text(driver));
        Assert.AreEqual(before, tree.Snapshot());
    }

    /// <summary>r lists what is at the path by now. It is still below the archive, as gdu sees it.</summary>
    [TestMethod]
    [DataRow("d")]
    [DataRow("e")]
    public void Run_DirectoryInTheArchiveScannedAgainWhereARealOneIsByNow_IsRefused(string key)
    {
        SessionDriver driver = Showing(new GduTuiOptions { NewScan = paths => new ScanTreeLoad(filter => TemporaryArchiveTree.Scan(filter, paths), IncludeEverythingScanFilter.Instance, paths) });
        Open(driver, "a.zip");
        Open(driver, "d");
        tree.ReplaceArchiveWithADirectory();
        string before = tree.Snapshot();

        driver.Type("r").FinishWork();
        Assert.IsFalse(driver.Session.Browser.ListsArchive);
        Select(driver, "x");
        driver.Type(key);

        Assert.Contains("x: items inside a browsed archive cannot be changed", Text(driver));
        driver.Press(KeyKind.Enter).Type("l").Press(KeyKind.Enter).FinishWork();
        Assert.AreEqual(before, tree.Snapshot());
    }

    /// <summary>Whatever asks for it, nothing in an archive has a place on the disk.</summary>
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void Prepare_ItemsInsideAndOutsideTheArchive_ChangesNothingForThoseInside(bool inParallel)
    {
        DiskDirectory archive = tree.Scan().Children.OfType<DiskDirectory>().Single(child => child.Name == "a.zip");
        tree.ReplaceArchiveWithADirectory();
        string before = tree.Snapshot();
        ItemDeleter deleter = new(DeletionFiles.ForThisMachine(), inParallel);

        foreach (DiskItem item in Below(archive))
        {
            foreach (DeletionMode mode in Enum.GetValues<DeletionMode>())
            {
                Assert.AreEqual(DeletionTarget.ArchiveRefusal, deleter.RefusalOf(item, mode));
                Assert.AreEqual(item is DiskDirectory { Children.Count: 0 } && mode == DeletionMode.Empty ? null : DeletionTarget.ArchiveRefusal, deleter.Prepare(item, mode)().Failure);
            }
        }

        Assert.AreEqual(DeletionTarget.ArchiveRefusal, deleter.RefusalOf(archive, DeletionMode.Empty));
        Assert.AreEqual(DeletionTarget.ArchiveRefusal, deleter.Prepare(archive, DeletionMode.Empty)().Failure);
        Assert.IsNull(deleter.RefusalOf(archive, DeletionMode.Delete));
        Assert.IsEmpty(DeletionTarget.Of(archive, OperatingSystem.IsWindows(), out _)!.Subdirectories);
        Assert.AreEqual(before, tree.Snapshot());
    }

    private static IEnumerable<DiskItem> Below(DiskDirectory directory) =>
        directory.Children.SelectMany(child => child is DiskDirectory inner ? [child, .. Below(inner)] : (DiskItem[])[child]);

    private SessionDriver Showing(GduTuiOptions? options = null)
    {
        SessionDriver driver = new(options);
        driver.Session.List(new TreeLoadResult(tree.Scan(), null));
        return driver;
    }

    private static void Select(SessionDriver driver, string name)
    {
        driver.Type("g");
        while (driver.Session.Browser.SelectedItem?.Name != name)
        {
            int row = driver.Session.Browser.SelectedRow;
            driver.Type("j");
            Assert.AreNotEqual(row, driver.Session.Browser.SelectedRow, name + " is not listed");
        }
    }

    private static void Open(SessionDriver driver, string name)
    {
        Select(driver, name);
        driver.Press(KeyKind.Enter);
        Assert.IsTrue(driver.Session.Browser.ListsArchive);
    }

    private static void Mark(SessionDriver driver, params string[] names)
    {
        foreach (string name in names)
        {
            Select(driver, name);
            driver.Type(" ");
        }
    }

    private static int RefuseEveryRow(SessionDriver driver, string key)
    {
        int rows = driver.Session.Browser.Rows.Count;
        driver.Type("g");
        for (int row = 0; row < rows; row++)
        {
            AssertRefused(driver, key);
            driver.Type("j");
        }

        return rows;
    }

    // Answering as if it had asked must do nothing either.
    private static void AssertRefused(SessionDriver driver, string key)
    {
        int row = driver.Session.Browser.SelectedRow;
        driver.Type(key);
        Assert.Contains(Refusal, Text(driver));
        driver.Press(KeyKind.Enter).FinishWork();
        Assert.DoesNotContain(Refusal, Text(driver));
        Assert.AreEqual(row, driver.Session.Browser.SelectedRow);
    }

    private static string Text(SessionDriver driver) =>
        string.Join(' ', driver.Rows(columns: 200, rows: 30).SelectMany(row => row.Split([' ', '║'], StringSplitOptions.RemoveEmptyEntries)));
}
