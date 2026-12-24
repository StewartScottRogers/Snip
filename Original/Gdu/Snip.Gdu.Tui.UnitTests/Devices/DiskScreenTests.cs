using Snip.Gdu.Report.Devices;
using Snip.Gdu.Tui.Actions.Deletion;
using Snip.Gdu.Tui.Input;

namespace Snip.Gdu.Tui.Devices;

/// <summary>What the keys do on the disk screen and in the scan of a chosen disk. Where gdu differs, ADR-0356 says why.</summary>
[TestClass]
public sealed class DiskScreenTests
{
    [TestMethod]
    [DataRow("Enter")]
    [DataRow("Right")]
    public void Press_EnterOrRight_ScansTheSelectedDisksMountPoint(string key)
    {
        DiskSession disks = new(DiskSession.Scannable);

        disks.Driver.Press(KeyKind.Down, Enum.Parse<KeyKind>(key)).FinishWork();

        Assert.AreSequenceEqual(["/work/u"], disks.Chosen);
        Assert.AreEqual(" --- /work/u ---", disks.PathRow);
        Assert.Contains("x", disks.Driver.Rows()[2]);
    }

    /// <summary>As in gdu, whose table keeps the disks' answer to Enter.</summary>
    [TestMethod]
    public void Press_InTheScanOfADisk_OnlyRightOpensADirectory()
    {
        DiskSession disks = new(DiskSession.Scannable);
        disks.Driver.Type("l").FinishWork().Press(KeyKind.Down, KeyKind.Enter);
        string afterEnter = disks.PathRow;

        disks.Driver.Press(KeyKind.Right);
        string afterRight = disks.PathRow;
        disks.Driver.Press(KeyKind.Left);
        string afterLeft = disks.PathRow;

        Assert.AreEqual(" --- /work/t ---", afterEnter);
        Assert.AreEqual(" --- /work/t/a ---", afterRight);
        Assert.AreEqual(" --- /work/t ---", afterLeft);
        Assert.AreSequenceEqual(["/work/t"], disks.Chosen);
    }

    [TestMethod]
    public void Press_LeftAtTheTopOfAScan_ReadsTheDisksAgainAndSelectsTheOneLeft()
    {
        DiskSession disks = new(DiskSession.Scannable);
        disks.Driver.Press(KeyKind.Down, KeyKind.Enter).FinishWork();
        disks.Reader.Disks = [FakeMountedDiskReader.Disk("/dev/new", "/work/new", 1000000, 500000), .. DiskSession.Scannable];

        disks.Driver.Type("h").FinishWork();

        Assert.AreSequenceEqual(["/dev/new", "/dev/first", "/dev/second"], disks.Devices);
        Assert.AreEqual("/work/u", disks.Driver.Session.Disks!.Disks.SelectedDisk!.MountPoint);
        Assert.AreEqual(" --- /work/u ---", disks.PathRow);
        Assert.AreEqual(2, disks.Reader.Readings);
    }

    [TestMethod]
    public void Press_LeftOnTheDisks_ReadsThemAgain()
    {
        DiskSession disks = new(DiskSession.Scannable);
        disks.Reader.Disks = [];

        disks.Driver.Press(KeyKind.Left).FinishWork();

        Assert.IsEmpty(disks.Devices);
        Assert.AreEqual(string.Empty, disks.PathRow);
    }

    [TestMethod]
    public void Press_WhileADiskDoesNotAnswer_OnlyQuits()
    {
        DiskSession disks = new(DiskSession.Scannable);
        disks.Driver.Press(KeyKind.Left);
        string before = disks.Driver.All();

        disks.Driver.Press(KeyKind.Down, KeyKind.Enter, KeyKind.Left).Type("ns?");

        Assert.AreEqual(before, disks.Driver.All());
        Assert.IsEmpty(disks.Chosen);
        Assert.IsNull(disks.Driver.Session.Outcome);
        Assert.IsNotNull(disks.Driver.Type("q").Session.Outcome);
        Assert.IsNotNull(new DiskSession().Driver.Press(KeyKind.Left, KeyKind.Interrupt).Session.Outcome);
    }

    [TestMethod]
    public void Finish_ADiskDoesNotAnswer_StopsWaitingForIt()
    {
        DiskSession disks = new();
        disks.Driver.Press(KeyKind.Left);
        disks.Driver.Fake.DoWorkBeside();

        disks.Driver.Session.Finish();

        Assert.IsTrue(disks.Reader.Cancellation.IsCancellationRequested);
    }

    [TestMethod]
    public void Press_LeftWhenTheDisksCannotBeRead_ShowsGdusErrorAndKeepsTheScan()
    {
        DiskSession disks = new(DiskSession.Scannable);
        disks.Driver.Press(KeyKind.Enter).FinishWork();
        disks.Reader.Error = "permission denied";

        string shown = disks.Driver.Press(KeyKind.Left).FinishWork().All(90, 20);
        disks.Reader.Error = null;
        disks.Driver.Press(KeyKind.Escape, KeyKind.Left).FinishWork();

        Assert.Contains("Error listing devices:", shown);
        Assert.Contains("permission denied", shown);
        Assert.Contains("big.bin", shown);
        Assert.IsTrue(disks.Driver.Session.Disks!.IsShown);
    }

    [TestMethod]
    public void Press_EnterOnADiskThatCannotBeScanned_ShowsWhyAndStaysOnTheDisks()
    {
        DiskSession disks = new(DiskSession.Scannable) { FailsToScan = true };

        string shown = disks.Driver.Press(KeyKind.Enter).FinishWork().All(90, 20);
        disks.Driver.Press(KeyKind.Escape);

        Assert.Contains("/work/gone", shown);
        Assert.IsTrue(disks.Driver.Session.Disks!.IsShown);
        Assert.AreEqual(string.Empty, disks.PathRow);
    }

    [TestMethod]
    public void Press_NoDisks_DoesNothing()
    {
        DiskSession disks = new([]);

        disks.Driver.Press(KeyKind.Enter, KeyKind.Right, KeyKind.Down, KeyKind.End, KeyKind.PageDown).FinishWork();

        Assert.IsEmpty(disks.Chosen);
        Assert.IsNull(disks.Driver.Session.Disks!.Disks.SelectedDisk);
    }

    /// <summary>gdu sorts by used size and by device name alone; the other keys count only for what the next key does.</summary>
    [TestMethod]
    [DataRow("", "made-up1 zebra apple inner nothing", "size desc")]
    [DataRow("s", "nothing inner apple zebra made-up1", "size asc")]
    [DataRow("ss", "made-up1 zebra apple inner nothing", "size desc")]
    [DataRow("n", "apple inner made-up1 nothing zebra", "name asc")]
    [DataRow("nn", "zebra nothing made-up1 inner apple", "name desc")]
    [DataRow("CM", "made-up1 zebra apple inner nothing", "size desc")]
    [DataRow("nCn", "apple inner made-up1 nothing zebra", "name asc")]
    public void Press_SortKeys_OrderTheDisksAsGduDoes(string keys, string devices, string footer)
    {
        DiskSession disks = new();

        string[] rows = disks.Driver.Type(keys).Rows(100, 10);

        Assert.AreEqual(devices, string.Join(' ', disks.Devices.Select(device => device["/dev/".Length..])));
        Assert.EndsWith(" Sorting by: " + footer, rows[^1]);
    }

    [TestMethod]
    public void Press_SortKey_KeepsDisksThatTieInOrder()
    {
        DiskSession disks = new([FakeMountedDiskReader.Disk("/dev/b", "/1", 9, 5), FakeMountedDiskReader.Disk("/dev/a", "/2", 9, 5)]);

        Assert.AreSequenceEqual(["/dev/b", "/dev/a"], disks.Devices);
        disks.Driver.Type("s");
        Assert.AreSequenceEqual(["/dev/b", "/dev/a"], disks.Devices);
    }

    /// <summary>An order the config file gives and disks have not leaves them as the system gave them.</summary>
    [TestMethod]
    public void Open_SortedByWhatDisksHaveNot_KeepsTheSystemsOrder()
    {
        DiskSession disks = new(options: new GduTuiOptions { SortBy = "mtime", SortOrder = "asc" });

        Assert.AreSequenceEqual(FakeMountedDiskReader.Measured.Select(disk => disk.Device), disks.Devices);
        Assert.EndsWith(" Sorting by: mtime asc", disks.Driver.Rows()[^1]);
    }

    [TestMethod]
    public void Press_EnterAfterSorting_ScansInTheOrderOfTheStart()
    {
        DiskSession disks = new(DiskSession.Scannable);

        disks.Driver.Type("n").Press(KeyKind.Enter).FinishWork();

        Assert.EndsWith(" Sorting by: size desc", disks.Driver.Rows(110)[^1]);
        Assert.AreEqual("size", disks.Driver.Session.Browser.SortName);
    }

    [TestMethod]
    [DataRow("", "/dev/made-up1")]
    [DataRow("j", "/dev/zebra")]
    [DataRow("jjk", "/dev/zebra")]
    [DataRow("k", "/dev/made-up1")]
    [DataRow("G", "/dev/nothing")]
    [DataRow("Gj", "/dev/nothing")]
    [DataRow("Gg", "/dev/made-up1")]
    public void Press_Movement_SelectsADiskAndNeverTheHeading(string keys, string selected)
    {
        Assert.AreEqual(selected, new DiskSession().Driver.Type(keys).Session.Disks!.Disks.SelectedDisk!.Device);
    }

    [TestMethod]
    public void Press_PageKeys_MoveByTheRowsShown()
    {
        DiskSession disks = new();
        _ = disks.Driver.Rows(100, 6);
        DiskBrowser browser = disks.Driver.Session.Disks!.Disks;

        disks.Driver.Press(KeyKind.PageDown);
        Assert.AreEqual(4, browser.SelectedRow);
        disks.Driver.Press(KeyKind.PageUp);
        Assert.AreEqual(1, browser.SelectedRow);
    }

    [TestMethod]
    [DataRow("Q", "")]
    [DataRow("lhQ", "/work/t")]
    [DataRow("lQ", "/work/t")]
    public void Press_CapitalQ_PrintsThePathLastShown(string keys, string printed)
    {
        DiskSession disks = new(DiskSession.Scannable);

        foreach (char key in keys)
        {
            disks.Driver.Type(key.ToString()).FinishWork();
        }

        Assert.AreSequenceEqual([printed], disks.Driver.Session.Outcome!.PrintedLines);
    }

    [TestMethod]
    public void Press_RInTheScanOfADisk_ScansWithWhatThatDiskLeavesOut()
    {
        DiskSession disks = new(DiskSession.Scannable);
        disks.Driver.Press(KeyKind.Enter).FinishWork();
        disks.Tree.Add("/work/t/new", Scanner.ScanEntryKind.RegularFile, 5);

        disks.Driver.Type("r").FinishWork();

        Assert.Contains("new", disks.Driver.All());
    }

    /// <summary>The working directory follows the scan alone: the disk screen has no directory.</summary>
    [TestMethod]
    public void Press_ChangingWorkingDirectory_StaysWhereItIsOnTheDisks()
    {
        DiskSession disks = new(DiskSession.Scannable, new GduTuiOptions { ChangesWorkingDirectory = true });

        disks.Driver.Press(KeyKind.Down);
        Assert.IsEmpty(disks.Driver.Fake.WorkingDirectories);
        disks.Driver.Press(KeyKind.Enter).FinishWork().Press(KeyKind.Left).FinishWork().Press(KeyKind.Down);

        Assert.AreSequenceEqual(["/work/u"], disks.Driver.Fake.WorkingDirectories);
    }

    [TestMethod]
    [DataRow(DeletionMode.Delete)]
    [DataRow(DeletionMode.Empty)]
    public void Deletion_OnTheDisks_NeverActsOnOne(object mode)
    {
        FakeDeletionFiles files = new();
        DeletionAction action = new((DeletionMode)mode, files);
        DiskSession neverScanned = new(DiskSession.Scannable);
        DiskSession scanned = new(DiskSession.Scannable);
        scanned.Driver.Press(KeyKind.Enter).FinishWork().Type("  ").Press(KeyKind.Left).FinishWork();

        foreach (DiskSession disks in (DiskSession[])[neverScanned, scanned])
        {
            string before = disks.Driver.All();
            action.Run(disks.Driver.Session);

            Assert.AreEqual(before, disks.Driver.All());
            disks.Driver.Press(KeyKind.Right, KeyKind.Enter).FinishWork();
        }

        Assert.IsEmpty(files.Changes);
    }

    /// <summary>gdu keeps marks and ignored rows for the next disk; here they go with the scan they were made in (ADR-0356).</summary>
    [TestMethod]
    public void Press_LeftWithMarksAndIgnoredRows_DropsThem()
    {
        DiskSession disks = new(DiskSession.Scannable);
        disks.Driver.Press(KeyKind.Enter).FinishWork().Type(" I").Press(KeyKind.Left).FinishWork();

        Assert.IsNull(disks.Driver.Session.Browser.Current);
        Assert.IsNull(disks.Driver.Session.Browser.SelectedItem);
        Assert.IsEmpty(disks.Driver.Session.Browser.MarkedItems);

        disks.Driver.Press(KeyKind.Enter).FinishWork();

        Assert.IsEmpty(disks.Driver.Session.Browser.MarkedItems);
        Assert.IsFalse(disks.Driver.Session.Browser.Rows.Any(row => row.IsIgnored));
    }

    [TestMethod]
    public void Deletion_AfterChoosingAnotherDisk_DeletesOnThatDiskAlone()
    {
        FakeDeletionFiles files = new();
        DiskSession disks = new(DiskSession.Scannable);
        disks.Driver.Press(KeyKind.Enter).FinishWork().Type("  ").Press(KeyKind.Left).FinishWork();
        disks.Driver.Press(KeyKind.Down, KeyKind.Enter).FinishWork();

        new DeletionAction(DeletionMode.Delete, files).Run(disks.Driver.Session);
        Assert.Contains("delete \"x\"?", disks.Driver.All());
        disks.Driver.Press(KeyKind.Tab, KeyKind.Enter).FinishWork();

        Assert.AreSequenceEqual(["delete /work/u/x"], files.Changes);
    }
}
