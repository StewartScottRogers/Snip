namespace Snip.Gdu.Report.Devices;

/// <summary>Which of Linux's mounts are listed; the covered and refused cases as gdu 6.0.0 answered them for made-up mounts.</summary>
[TestClass]
public sealed class LinuxMountedDiskReaderTests
{
    private const string Table = """
        337 457 0:50 / /m/one rw,relatime - tmpfs /dev/made-up1 rw,size=10240k,mode=755
        368 457 0:51 / /m/with\040space rw,relatime shared:1 master:2 - tmpfs /dev/x rw,size=100k
        369 457 0:52 / /m/snap/x rw,relatime - tmpfs /dev/snapdev rw,size=1024k
        371 457 0:53 / /m/e rw,relatime - tmpfs notlisted rw,size=1024k
        339 371 0:54 / /m/e rw,relatime - tmpfs /dev/e rw,size=1024k

        """;

    [TestMethod]
    public void Read_ListsDevicesButNoSnapPackageOrOtherMount()
    {
        CollectionAssert.AreEqual(
            new[] { "/dev/made-up1 on /m/one", "/dev/x on /m/with space", "/dev/e on /m/e" },
            Listed(Table));
    }

    /// <summary>A mount over another hides it, and what was mounted below it.</summary>
    [TestMethod]
    public void Read_CoveredMount_IsLeftOutWithTheMountsUnderIt()
    {
        CollectionAssert.AreEqual(
            new[] { "/dev/x on /m/with space", "/dev/e on /m/e", "/dev/cover on /m/one" },
            Listed(Table
                + "372 337 0:55 / /m/one/in rw - tmpfs /dev/inner rw\n"
                + "374 372 0:57 / /m/one/in/deep rw - tmpfs /dev/deeper rw\n"
                + "373 337 0:56 / /m/one rw - tmpfs /dev/cover rw\n"));
    }

    [TestMethod]
    [DataRow("zfs", "pool/home", true)]
    [DataRow("nfs", "host.example:/export", true)]
    [DataRow("nfs4", "host.example:/export", true)]
    [DataRow("cifs", "//host.example/share", false)]
    [DataRow("overlay", "overlay", false)]
    public void Read_NotADevice_IsListedByItsType(string type, string device, bool expected)
    {
        Assert.AreEqual(expected, Listed($"20 1 0:44 / /mnt/a rw - {type} {device} rw").Length == 1);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("20 1 0:11")]
    [DataRow("21 1 0:12 / /missing-separator rw")]
    [DataRow("22 1 0:13 / /missing-source rw - ext4")]
    [DataRow("23 1 0:13 / - rw - ext4 /dev/example rw")]
    public void Read_MalformedLine_IsPassedOver(string line)
    {
        Assert.IsEmpty(Listed(line));
    }

    [TestMethod]
    public void Read_MountsNamingThemselvesOrEachOtherAsParent_AreListed()
    {
        CollectionAssert.AreEqual(
            new[] { "/dev/a on /first", "/dev/b on /second", "/dev/c on /" },
            Listed("1 2 0:1 / /first rw - ext4 /dev/a rw\n2 1 0:2 / /second rw - ext4 /dev/b rw\n3 3 0:3 / / rw - ext4 /dev/c rw\n"));
    }

    [TestMethod]
    public void Read_ACapacityTheSystemRefuses_StopsWithItsReasonAndAsksNoFurther()
    {
        List<string> asked = [];
        LinuxMountedDiskReader reader = new(_ => Table, mountPoint =>
        {
            asked.Add(mountPoint);
            return new DiskCapacityReading(default, "permission denied");
        });

        MountedDiskList list = reader.Read(CancellationToken.None);

        Assert.AreEqual("permission denied", list.Error);
        Assert.IsEmpty(list.Disks);
        CollectionAssert.AreEqual(new[] { "/m/one" }, asked);
    }

    [TestMethod]
    public void Read_NoMountTable_IsGosOpenError()
    {
        Assert.AreEqual("open /proc/self/mountinfo: no such file or directory", ErrorWhenOpeningThrows(new FileNotFoundException()));
        Assert.AreEqual("open /proc/self/mountinfo: permission denied", ErrorWhenOpeningThrows(new UnauthorizedAccessException()));
    }

    [TestMethod]
    public void Read_AMountThatDoesNotAnswer_ReturnsWhenCancelled()
    {
        using ManualResetEventSlim answered = new();
        using CancellationTokenSource cancellation = new();
        LinuxMountedDiskReader reader = new(_ => Table, _ =>
        {
            cancellation.Cancel();
            answered.Wait(CancellationToken.None);
            return default;
        });

        try
        {
            Assert.ThrowsExactly<TaskCanceledException>(() => reader.Read(cancellation.Token));
        }
        finally
        {
            answered.Set();
        }
    }

    private static string[] Listed(string table) =>
        [.. new LinuxMountedDiskReader(_ => table, _ => default).Read(CancellationToken.None).Disks.Select(disk => $"{disk.Device} on {disk.MountPoint}")];

    private static string? ErrorWhenOpeningThrows(Exception failure) =>
        new LinuxMountedDiskReader(_ => throw failure, _ => default).Read(CancellationToken.None).Error;
}
