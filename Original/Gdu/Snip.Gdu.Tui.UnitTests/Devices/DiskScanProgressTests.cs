using Snip.Gdu.Report.Devices;
using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Screen;

namespace Snip.Gdu.Tui.Devices;

/// <summary>The bar below a chosen disk's scan and the terminal's own indicator, as gdu 6.0.0 drew and wrote them.</summary>
[TestClass]
public sealed class DiskScanProgressTests
{
    [TestMethod]
    public void Draw_WhileADiskIsScanned_ShowsHowMuchOfItWasFound()
    {
        DiskSession disks = new([FakeMountedDiskReader.Disk("/dev/first", "/work/t", 152018, 0)]);

        disks.Driver.Press(KeyKind.Enter);
        string[] atTheStart = disks.Driver.Rows(60, 15);
        disks.Driver.Fake.DoWorkBeside();
        ScreenBuffer screen = disks.Driver.Session.Draw(60, 15);

        Assert.AreEqual("┌───────────────────── Scanning... ─────────────────────┐", BoxIn(atTheStart[2]));
        Assert.AreSequenceEqual(
            [
                "└───────────────────────────────────────────────────────┘",
                "┌────────────────────── Progress ───────────────────────┐",
                "│" + new string('░', 49) + "   0% │",
                "└───────────────────────────────────────────────────────┘",
            ],
            atTheStart[9..13].Select(BoxIn));
        Assert.AreEqual("│" + new string('█', 24) + new string('░', 25) + "  50% │", BoxIn(SessionDriver.Rows(screen)[11]));
        Assert.AreEqual(new CellStyle(TerminalColour.Palette(2)), screen[11, 2].Style);
        Assert.AreEqual(new CellStyle(TerminalColour.Palette(8)), screen[11, 50].Style);
    }

    [TestMethod]
    public void TellTerminal_EachChange_IsWrittenOnceAndClearedAtTheEnd()
    {
        DiskSession disks = new([FakeMountedDiskReader.Disk("/dev/first", "/work/t", 100, 0)]);

        disks.Driver.Press(KeyKind.Enter).Session.FinishWork();
        disks.Driver.Session.FinishWork();
        disks.Driver.FinishWork().FinishWork();

        Assert.AreSequenceEqual(["\e]9;4;1;0\e\\", "\e]9;4;0;0\e\\"], disks.TerminalProgress);
    }

    /// <summary>Files that share blocks can add up to more than the disk.</summary>
    [TestMethod]
    public void Draw_MoreFoundThanTheDiskHolds_IsAHundredPercent()
    {
        DiskSession disks = new([FakeMountedDiskReader.Disk("/dev/first", "/work/t", 100, 0)]);

        disks.Driver.Press(KeyKind.Enter).Fake.DoWorkBeside();

        Assert.Contains("█ 100% ", disks.Driver.All(60, 15));
        Assert.IsNotNull(disks.Driver.Rows(5, 15));
    }

    [TestMethod]
    [DataRow(0L, true)]
    [DataRow(100L, false)]
    public void Draw_DiskOfNoSizeOrBarTurnedOff_ShowsTheScanAlone(long size, bool showsBar)
    {
        FakeMountedDiskReader reader = new() { Disks = [FakeMountedDiskReader.Disk("/dev/first", "/work/t", size, 0)] };
        FixtureTree tree = new();
        TuiDisks source = new(reader.Read, (_, _) => tree.NewScans(Scanner.IncludeEverythingScanFilter.Instance)) { ShowsProgressBar = showsBar };
        SessionDriver driver = new(new GduTuiOptions { Disks = source });
        driver.Session.Disks!.Open(reader.Disks);

        string shown = driver.Press(KeyKind.Enter).All(60, 15);

        Assert.Contains(" Scanning... ", shown);
        Assert.DoesNotContain(" Progress ", shown);
    }

    /// <summary>As in gdu, only the scan of a chosen disk has a bar.</summary>
    [TestMethod]
    public void Draw_Rescan_ShowsNoBar()
    {
        DiskSession disks = new(DiskSession.Scannable);

        string shown = disks.Driver.Press(KeyKind.Enter).FinishWork().Type("r").All(60, 15);

        Assert.Contains(" Scanning... ", shown);
        Assert.DoesNotContain(" Progress ", shown);
    }

    [TestMethod]
    public void WriteError_NotGiven_WritesNowhere()
    {
        TuiDisks source = new(_ => new MountedDiskList([], null), (_, _) => null!);

        source.WriteError("x");

        Assert.IsTrue(source.ShowsProgressBar);
    }

    // The table of disks stays behind the box, on both sides of it.
    private static string BoxIn(string row) => row[1..58];
}
