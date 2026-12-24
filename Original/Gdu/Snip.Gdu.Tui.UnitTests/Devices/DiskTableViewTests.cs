using Snip.Gdu.Report.Devices;
using Snip.Gdu.Report.Text;
using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Screen;

namespace Snip.Gdu.Tui.Devices;

/// <summary>The rows, footer and colours of the disk screen, each as gdu 6.0.0 drew it on Linux in a pseudo-terminal for made-up mounts.</summary>
[TestClass]
public sealed class DiskTableViewTests
{
    private const string Header = " gdu ~ Use arrow keys to navigate, press ? for help";

    [TestMethod]
    public void Draw_Disks_IsGdusTableAndFooter()
    {
        DiskSession disks = new();

        Assert.AreSequenceEqual(
            [
                Header,
                "",
                "Device name   Size      Used      Used part    Free      Mount point",
                "/dev/made-up1 10.0 MiB  3.4 MiB    ███▍      ▏ 6.6 MiB   /m/one",
                "/dev/zebra    1.0 MiB   204.0 KiB  █▉        ▏ 820.0 KiB /m/two",
                "/dev/apple    100.0 KiB 100.0 KiB  ██████████▏ 0 B       /m/with space",
                "/dev/inner    1.0 MiB   60.0 KiB   ▌         ▏ 964.0 KiB /m/one/inner",
                "/dev/nothing  0 B       0 B                  ▏ 0 B       /m/unlimited",
                "",
                " Total usage: 3.8 MiB Sorting by: size desc",
            ],
            disks.Driver.Rows(100, 10));
    }

    [TestMethod]
    public void Draw_NoDisks_IsTheHeadingAndNothingUsed()
    {
        DiskSession disks = new([]);

        Assert.AreSequenceEqual(
            [Header, "", "Device name Size Used Used part Free Mount point", "", "", " Total usage: 0 B Sorting by: size desc"],
            disks.Driver.Rows(80, 6));
    }

    [TestMethod]
    public void Draw_WithoutUnicodeInSiUnits_IsHashesAndThoseUnits()
    {
        DiskSession disks = new(options: new GduTuiOptions { UseUnicodeBars = false, SizeText = new TextListingOptions { UseSIPrefix = true } });

        string[] rows = disks.Driver.Rows(100, 10);

        Assert.AreEqual("/dev/zebra    1.0 MB   208.9 kB [#         ] 839.7 kB /m/two", rows[4]);
        Assert.AreEqual("/dev/apple    102.4 kB 102.4 kB [##########] 0 B      /m/with space", rows[5]);
    }

    [TestMethod]
    [DataRow(true, "#3498db", "#edb20a", 2)]
    [DataRow(false, "white", "white", 8)]
    public void Draw_Colours_AreGdus(bool useColours, string name, string used, int selected)
    {
        ScreenBuffer screen = new DiskSession(options: new GduTuiOptions { UseColours = useColours }).Driver.Session.Draw(100, 10);

        TerminalColour white = TerminalColour.Palette(15);
        Assert.AreEqual(new CellStyle(white), screen[2, 0].Style);
        Assert.AreEqual(new CellStyle(white, TerminalColour.Palette((byte)selected), IsBold: true), screen[3, 0].Style);
        Assert.AreEqual(screen[3, 0].Style, screen[3, 13].Style);
        Assert.AreEqual(new CellStyle(NamedColour.Find(name), IsBold: true), screen[4, 0].Style);
        Assert.AreEqual(new CellStyle(white), screen[4, 14].Style);
        Assert.AreEqual(new CellStyle(NamedColour.Find(used), IsBold: true), screen[4, 24].Style);
        Assert.AreEqual(new CellStyle(white, IsBold: true), screen[4, 30].Style);
        Assert.AreEqual(new CellStyle(NamedColour.Find(name), IsBold: true), screen[4, 57].Style);
    }

    /// <summary>Columns are as wide as the rows shown need, so they change as the heading scrolls away.</summary>
    [TestMethod]
    public void Draw_LowScreen_ScrollsTheHeadingAway()
    {
        DiskSession disks = new();
        _ = disks.Driver.Rows(100, 7);

        string[] rows = disks.Driver.Type("G").Rows(100, 7);

        Assert.AreSequenceEqual(
            [
                "/dev/zebra   1.0 MiB   204.0 KiB  █▉        ▏ 820.0 KiB /m/two",
                "/dev/apple   100.0 KiB 100.0 KiB  ██████████▏ 0 B       /m/with space",
                "/dev/inner   1.0 MiB   60.0 KiB   ▌         ▏ 964.0 KiB /m/one/inner",
                "/dev/nothing 0 B       0 B                  ▏ 0 B       /m/unlimited",
            ],
            rows[2..6]);
    }

    [TestMethod]
    public void Draw_NarrowScreen_CutsTheLastColumnThatFits()
    {
        SessionDriver driver = new DiskSession().Driver;

        Assert.AreEqual("Device name   Size      Used      Used part    Free      Mo…", driver.Rows(60, 10)[2]);
        Assert.AreEqual("/dev/zebra    1.0 MiB   204.0 KiB  █▉        ▏ 820.0 KiB /m/", driver.Rows(60, 10)[4]);
        Assert.AreEqual("Device name   Size      Used", driver.Rows(28, 10)[2]);
        Assert.AreEqual("Devi…", driver.Rows(5, 10)[2]);
        Assert.AreEqual("/dev/", driver.Rows(5, 10)[4]);
    }

    [TestMethod]
    public void Draw_VeryLongName_LeavesTheOtherColumnsNoSpace()
    {
        SessionDriver driver = new DiskSession([FakeMountedDiskReader.Disk("/dev/" + new string('7', 95), "/m/two", 1048576, 0)]).Driver;

        Assert.AreEqual("/dev/" + new string('7', 54) + "…", driver.Rows(60, 8)[3]);
        Assert.AreEqual("Device name" + new string(' ', 90) + "Size", driver.Rows(108, 8)[2]);
    }

    /// <summary>gdu drops control characters and lets what looks like a tview tag act as one.</summary>
    [TestMethod]
    public void Draw_NameWithATagOrAControlCharacter_ShowsNeither()
    {
        string row = new DiskSession([FakeMountedDiskReader.Disk("/dev/[blue]t[]", "/m/\e[31mred", 1048576, 0)]).Driver.Rows(100, 8)[3];

        Assert.StartsWith("/dev/t[] ", row);
        Assert.EndsWith(" /m/[31mred", row);
    }

    /// <summary>A network file system may tell of more free space than it has.</summary>
    [TestMethod]
    public void Draw_MoreFreeThanItsSize_HasAnEmptyBar()
    {
        string row = new DiskSession([new MountedDisk("/dev/x", "/m/x", new DiskCapacity(1024, 2048))]).Driver.Rows(100, 8)[3];

        Assert.Contains("-1.0 KiB" + new string(' ', 22) + "▏ 2.0 KiB /m/x", row);
    }

    [TestMethod]
    public void Footer_DisksThatHoldMoreThanAnInt64_WrapsTheTotalAround()
    {
        MountedDisk full = new("/dev/x", "/m/x", new DiskCapacity(9_000_000_000_000_000_000, 0));

        Assert.StartsWith(" Total usage: -396.8 PiB ", new DiskSession([full, full with { MountPoint = "/m/y" }]).Driver.Rows(100, 8)[^1]);
    }

    [TestMethod]
    public void Draw_FilterOpen_StandsBeforeTheFooter()
    {
        DiskSession disks = new(DiskSession.Scannable);
        disks.Driver.Press(KeyKind.Enter).FinishWork().Type("/o").Press(KeyKind.Tab, KeyKind.Left).FinishWork();

        string footer = disks.Driver.Rows(100, 10)[^1];

        Assert.StartsWith("Name: o ", footer);
        Assert.Contains(" Total usage: 87.9 KiB Sorting by: size desc", footer);
    }
}
