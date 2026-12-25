using Snip.Gdu.Report.Text;
using Snip.Gdu.Report.Text.Colour;

namespace Snip.Gdu.Report.Devices;

/// <summary>Each table as gdu 6.0.0 printed it on Linux for tmpfs mounts of these sizes under these made-up names.</summary>
[TestClass]
public sealed class MountedDiskTableFormatterTests
{
    private const string Heading = "                        Device      Size      Used      Free Used% Mount point\n";

    private static readonly MountedDisk[] Disks =
    [
        new("/dev/made-up1", "/m/one", new DiskCapacity(10485760, 6815744)),
        new("/dev/x", "/m/with space", new DiskCapacity(102400, 0)),
        new(@"/dev/a\040very\040long\040name", "/m/three", new DiskCapacity(3221225472, 3221225472)),
    ];

    [TestMethod]
    public void Format_NoDisks_PrintsTheHeadingInAColumnAsWideAsDevices()
    {
        Assert.AreEqual(" Device      Size      Used      Free Used% Mount point\n", MountedDiskTableFormatter.Format([], new TextListingOptions()));
    }

    [TestMethod]
    public void Format_Disks_RightAlignsEveryColumnButTheMountPoint()
    {
        Assert.AreEqual(
            Heading
            + "                 /dev/made-up1  10.0 MiB   3.5 MiB   6.5 MiB   35% /m/one\n"
            + "                        /dev/x 100.0 KiB 100.0 KiB       0 B  100% /m/with space\n"
            + "/dev/a\\040very\\040long\\040name   3.0 GiB       0 B   3.0 GiB    0% /m/three\n",
            MountedDiskTableFormatter.Format(Disks, new TextListingOptions()));
    }

    [TestMethod]
    public void Format_FixedUnit_LetsALongSizePushItsLineOut()
    {
        Assert.AreEqual(
            Heading
            + "                 /dev/made-up1 10240.0 KiB 3584.0 KiB 6656.0 KiB   35% /m/one\n"
            + "                        /dev/x 100.0 KiB 100.0 KiB   0.0 KiB  100% /m/with space\n"
            + "/dev/a\\040very\\040long\\040name 3145728.0 KiB   0.0 KiB 3145728.0 KiB    0% /m/three\n",
            MountedDiskTableFormatter.Format(Disks, new TextListingOptions { FixedUnit = FixedSizeUnit.Kilo }));
    }

    [TestMethod]
    public void Format_NameBeyondAscii_IsMeasuredInBytesAndPaddedInCharacters()
    {
        MountedDisk[] disks = [new("/dev/é", "/m/é", new DiskCapacity(1048576, 1048576)), new("/dev/zero-size", "/m/three", default)];

        Assert.AreEqual(
            "        Device      Size      Used      Free Used% Mount point\n"
            + "        /dev/é   1.0 MiB       0 B   1.0 MiB    0% /m/é\n"
            + "/dev/zero-size       0 B       0 B       0 B    0% /m/three\n",
            MountedDiskTableFormatter.Format(disks, new TextListingOptions()));
        Assert.AreEqual(
            "     Device      Size      Used      Free Used% Mount point\n   /dev/ééé   1.0 MiB       0 B   1.0 MiB    0% /m/é\n",
            MountedDiskTableFormatter.Format([disks[0] with { Device = "/dev/ééé" }], new TextListingOptions()));
    }

    [TestMethod]
    public void Format_ControlsAsText_MeasuresTheDeviceAsItIsShown()
    {
        MountedDisk[] disks = [new("/dev/\u001b", "/m/\n", new DiskCapacity(1048576, 1048576)), new("/dev/zero", "/m/\t", default)];

        Assert.AreEqual(
            "   Device      Size      Used      Free Used% Mount point\n"
            + "/dev/\\x1b   1.0 MiB       0 B   1.0 MiB    0% /m/\\n\n"
            + "/dev/zero       0 B       0 B       0 B    0% /m/\t\n",
            MountedDiskTableFormatter.Format(disks, new TextListingOptions { ShowControlsAsText = true }));
    }

    /// <summary>1% and 3% measured with gdu, of 0.5 and 2.5; the others follow its rounding.</summary>
    [TestMethod]
    [DataRow(819200L, 815104L, "    1% ")]
    [DataRow(163840L, 159744L, "    3% ")]
    [DataRow(1000L, 976L, "    2% ")]
    [DataRow(100L, 105L, "   -5% ")]
    public void Format_UsedPercent_RoundsHalfAwayFromZero(long size, long free, string expected)
    {
        string table = MountedDiskTableFormatter.Format([new("/dev/a", "/", new DiskCapacity(size, free))], new TextListingOptions());

        StringAssert.Contains(table, expected);
    }


    [TestMethod]
    public void Format_AtATerminal_PaintsSizesAndPercentagesAndPadsTheEscapesToo()
    {
        MountedDisk[] disks = [new("/dev/made-up1", "/m/one", new DiskCapacity(10485760, 4485120)), Disks[1]];

        Assert.AreEqual(
            "       Device      Size      Used      Free Used% Mount point\n"
            + "/dev/made-up1 \u001b[33;1m10.0\u001b[0;22m MiB \u001b[33;1m5.7\u001b[0;22m MiB \u001b[33;1m4.3\u001b[0;22m MiB \u001b[31;1m57%\u001b[0;22m /m/one\n"
            + "       /dev/x \u001b[33;1m100.0\u001b[0;22m KiB \u001b[33;1m100.0\u001b[0;22m KiB    \u001b[33;1m0\u001b[0;22m B \u001b[31;1m100%\u001b[0;22m /m/with space\n",
            MountedDiskTableFormatter.Format(disks, new TextListingOptions(), BoldColourText.Escaped));
    }

    [TestMethod]
    public void Format_AtATerminalWithoutEscapes_KeepsTheWideColumns()
    {
        Assert.AreEqual(
            " Device      Size      Used      Free Used% Mount point\n /dev/x            100.0 KiB            100.0 KiB                  0 B             100% /m/with space\n",
            MountedDiskTableFormatter.Format([Disks[1]], new TextListingOptions(), BoldColourText.Plain));
    }
}
