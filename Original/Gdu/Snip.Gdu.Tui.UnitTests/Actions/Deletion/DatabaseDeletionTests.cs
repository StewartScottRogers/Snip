using Snip.Gdu.Scanner;
using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Loading;

namespace Snip.Gdu.Tui.Actions.Deletion;

/// <summary>Deleting and emptying in a listing that a database keeps (<c>--db</c>), on fakes: what is stored, and when.</summary>
[TestClass]
public sealed class DatabaseDeletionTests
{
    private readonly FakeDeletionFiles files = new();
    private readonly FixtureTree disk = new();
    private readonly List<string> stored = [];
    private string? storeFailure;

    [TestMethod]
    [DataRow("Delete", "/work/t: big.bin empty link, 4 items, 9 bytes")]
    [DataRow("Empty", "/work/t: a big.bin empty link, 5 items, 9 bytes")]
    public void Run_ItemWithADatabase_StoresTheTreeOnceItIsGone(string mode, string expected)
    {
        SessionDriver driver = Do(Showing().Type("j"), Enum.Parse<DeletionMode>(mode));
        int storedEarly = stored.Count;

        driver.FinishWork();
        string whileStoring = driver.All();
        driver.FinishWork();

        Assert.AreEqual(0, storedEarly);
        Assert.Contains("ing a...", whileStoring);
        Assert.AreSequenceEqual([expected.Replace("9 bytes", "70009 bytes", StringComparison.Ordinal)], stored);
        Assert.DoesNotContain("ing a...", driver.All());
    }

    [TestMethod]
    public void Run_DatabaseCannotBeUpdated_SaysSoAndListsWhatIsLeft()
    {
        storeFailure = "it is locked";

        SessionDriver driver = Do(Showing(), DeletionMode.Delete).FinishWork().FinishWork();

        Assert.Contains("because it was not", driver.All(columns: 100, rows: 20));
        Assert.AreEqual(3, driver.Session.Browser.Rows.Count);
    }

    [TestMethod]
    public void Run_NothingDeleted_DoesNotTouchTheDatabase()
    {
        files.Failures["/work/t/big.bin"] = "in use";

        SessionDriver driver = Do(Showing(), DeletionMode.Delete).FinishWork().FinishWork();

        Assert.IsEmpty(stored);
        Assert.Contains("Can't delete big.bin", driver.All(columns: 100, rows: 20));
    }

    [TestMethod]
    public void Run_ItemOfAnEarlierRunThatHasChanged_IsLeftAloneUntilItIsScannedAgain()
    {
        disk.Add("/work/t/big.bin", ScanEntryKind.RegularFile, 70001);
        SessionDriver driver = Showing(isOfEarlierRun: true);

        Do(driver, DeletionMode.Delete).FinishWork().FinishWork();
        string refusal = driver.All(columns: 100, rows: 20);
        driver.Press(KeyKind.Enter);
        Do(driver, DeletionMode.Empty).FinishWork().FinishWork();
        driver.Press(KeyKind.Enter);

        Assert.Contains("Can't delete big.bin", refusal);
        Assert.IsEmpty(files.Changes);
        Assert.IsEmpty(stored);

        driver.Type("r").FinishWork();
        Do(driver, DeletionMode.Delete).FinishWork().FinishWork();

        Assert.IsFalse(driver.Session.ListsEarlierRun);
        Assert.AreSequenceEqual(["delete /work/t/big.bin"], files.Changes);
        Assert.HasCount(1, stored);
    }

    [TestMethod]
    public void Run_ItemOfAnEarlierRunThatIsAsStored_IsDeleted()
    {
        Do(Showing(isOfEarlierRun: true), DeletionMode.Delete).FinishWork().FinishWork();

        Assert.AreSequenceEqual(["delete /work/t/big.bin"], files.Changes);
        Assert.HasCount(1, stored);
    }

    /// <summary>As the UI ends at once then, what is deleted by then must still leave the database.</summary>
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void Finish_UiEndedBeforeTheDeletionWasStored_StoresWhatIsGone(bool isTreeChanged)
    {
        SessionDriver driver = Do(Showing(), DeletionMode.Delete);
        driver.Fake.DoWorkBeside();
        if (isTreeChanged)
        {
            driver.Session.FinishWork();
        }

        driver.Press(KeyKind.Interrupt).Session.Finish();

        Assert.AreSequenceEqual(["/work/t: a empty link, 7 items, 6009 bytes"], stored);
    }

    [TestMethod]
    public void Finish_DeletionWasStored_StoresNothingMore()
    {
        SessionDriver driver = Do(Showing(), DeletionMode.Delete).FinishWork().FinishWork();

        driver.Session.Finish();

        Assert.HasCount(1, stored);
    }

    private SessionDriver Showing(bool isOfEarlierRun = false)
    {
        GduTuiOptions options = new()
        {
            Database = new TuiDatabase(Store, disk),
            NewScan = disk.NewScans(IncludeEverythingScanFilter.Instance),
        };
        SessionDriver driver = new(options);
        driver.Session.List(new TreeLoadResult(FixtureTree.Scan("/work/t"), null) { IsOfEarlierRun = isOfEarlierRun });
        return driver;
    }

    private string? Store(DiskItem top)
    {
        IEnumerable<string> names = ((DiskDirectory)top).Children.Select(child => child.Name).Order(StringComparer.Ordinal);
        stored.Add($"{top.FullPath}: {string.Join(' ', names)}, {top.ItemCount} items, {top.DiskUsage} bytes");
        return storeFailure;
    }

    private SessionDriver Do(SessionDriver driver, DeletionMode mode)
    {
        new DeletionAction(mode, files).Run(driver.Session);
        return driver.Type("l").Press(KeyKind.Enter);
    }
}
