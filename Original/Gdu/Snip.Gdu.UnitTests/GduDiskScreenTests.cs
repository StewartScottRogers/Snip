using Snip.Gdu.Report.Devices;

namespace Snip.Gdu;

/// <summary>
/// <c>snip disk --show-disks</c> in the terminal UI, over made-up mounts on the in-memory disk: /work/t, larger, with another file system
/// at /work/t/c, and /work/t/a. Each answer is as gdu 6.0.0 gave it on Linux for tmpfs mounts, unless ADR-0356 says otherwise.
/// </summary>
[TestClass]
public sealed class GduDiskScreenTests
{
    // What the screen of a scan has and that of the disks does not.
    private const string ScanShown = "Apparent";

    private static readonly LinuxMountedDiskReader Mounts = new(
        _ => """
            337 457 0:50 / /work/t rw - tmpfs /dev/made-up1 rw
            338 337 0:51 / /work/t/c rw - tmpfs tmpfs rw
            339 337 0:52 / /work/t/a rw - tmpfs /dev/x rw

            """,
        mountPoint => new DiskCapacityReading(mountPoint == "/work/t" ? new DiskCapacity(10485760, 6815744) : new DiskCapacity(102400, 0), null));

    private readonly GduTestMachine machine = new() { OutputIsTerminal = true, MountedDisks = Mounts };

    [TestMethod]
    [DataRow("-d")]
    [DataRow("-d", "nosuch")]
    [DataRow("-d", "--archive-browsing")]
    public void Run_ShowDisksAtATerminal_ShowsTheDisksUntilQ(params string[] arguments)
    {
        (int exitCode, string output, string error) = machine.Run(arguments);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("\e]9;4;0;0\e\\", error);
        StringAssert.Contains(machine.Terminal.Written, "/dev/made-up1");
        StringAssert.Contains(machine.Terminal.Written, " Total usage: ");
    }

    [TestMethod]
    public void Run_CapitalQBeforeAScan_PrintsAnEmptyLine()
    {
        machine.Terminal.Keys = "Q";

        Assert.AreEqual("\n", machine.Run("-d").Output);
    }

    [TestMethod]
    public void Run_ChosenDisk_IsScannedWithoutWhatElseIsMountedBelowIt()
    {
        string written = Choose("Q", "-d");

        StringAssert.Contains(written, "--- /work/t ---");
        StringAssert.Contains(written, "/.h");
        Assert.IsFalse(written.Contains("▏/a", StringComparison.Ordinal));
        Assert.IsFalse(written.Contains("▏/c", StringComparison.Ordinal));
    }

    /// <summary>Nothing is mounted below /work/t/a, the disk with less used.</summary>
    [TestMethod]
    public void Run_SecondDisk_IsScannedWhole()
    {
        machine.Terminal.Keys = "j\r";
        machine.Terminal.LaterSteps.Enqueue(new(ScanShown, "Q"));

        Assert.AreEqual("/work/t/a\n", machine.Run("-d").Output);
        StringAssert.Contains(machine.Terminal.Written, "one.txt");
    }

    /// <summary>--no-cross adds what is mounted below the directories named, though they are not what is scanned.</summary>
    [TestMethod]
    public void Run_ChosenDiskWithNoCross_LeavesThatOutToo()
    {
        machine.Disk.MountPoints.AddRange(["/", "/work/t/.h"]);

        string written = Choose("q", "-d", "-x", "t");

        Assert.IsFalse(written.Contains("▏/.h", StringComparison.Ordinal));
    }

    /// <summary>gdu asks each directory of a chosen disk for its device under --no-cross, mounted or not (a btrfs subvolume).</summary>
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Run_ChosenDiskWithADirectoryOnAnotherDevice_LeavesItOutUnderNoCross(bool noCross)
    {
        machine.Disk.OnDevice("/work/t", 1).OnDevice("/work/t/.h", 2);

        string written = noCross ? Choose("q", "-d", "-x", "t") : Choose("q", "-d", "t");

        Assert.AreNotEqual(noCross, written.Contains("▏/.h", StringComparison.Ordinal));
    }

    /// <summary>A disk unmounted since it was listed is scanned all the same, and nothing is found.</summary>
    [TestMethod]
    public void Run_ChosenDiskIsGone_ListsNothing()
    {
        GduTestMachine unmounted = new()
        {
            OutputIsTerminal = true,
            MountedDisks = new LinuxMountedDiskReader(_ => "337 457 0:50 / /work/gone rw - tmpfs /dev/x rw\n", _ => new DiskCapacityReading(new DiskCapacity(100, 50), null)),
        };
        unmounted.Terminal.Keys = "\r";
        unmounted.Terminal.LaterSteps.Enqueue(new(ScanShown, "Q"));

        (int exitCode, string output, _) = unmounted.Run("-d");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("/work/gone\n", output);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Run_ProgressBarInTheConfigFile_ShowsItOrNot(bool shows)
    {
        machine.ConfigFiles.Files["/work/c.yaml"] = $"style:\n  progress-modal:\n    show-disk-progress-bar: {(shows ? "true" : "false")}\n";
        machine.Terminal.Keys = "\r";
        machine.Terminal.LaterSteps.Enqueue(new(ScanShown, "q"));

        (_, _, string error) = machine.Run("--config-file", "/work/c.yaml", "-d");

        Assert.AreEqual(shows, error.Contains("\e]9;4;0;0\e\\\e]9;4;0;0\e\\", StringComparison.Ordinal));
    }

    [TestMethod]
    public void Run_DisksThatCannotBeRead_FailsBeforeTheUi()
    {
        GduTestMachine refused = new()
        {
            OutputIsTerminal = true,
            MountedDisks = new LinuxMountedDiskReader(_ => "337 457 0:50 / /p rw - tmpfs /dev/x rw\n", _ => new DiskCapacityReading(default, "permission denied")),
        };

        (int exitCode, _, string error) = refused.Run("-d");

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual("Error: loading mount points: permission denied\n", error);
        Assert.AreEqual(string.Empty, refused.Terminal.Written);
    }

    [TestMethod]
    public void Run_ReadFromStorage_CannotGoWithIt()
    {
        (int exitCode, _, string error) = machine.Run("-d", "-r", "--db", "/work/x.sqlite");

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual("Error: --show-disks and --read-from-storage cannot be used at once\n", error);
    }

    /// <summary>As in gdu, the database holds the scan of the disk chosen last.</summary>
    [TestMethod]
    public void Run_ChosenDiskWithDb_IsStored()
    {
        string directory = Directory.CreateTempSubdirectory("snip-gdu-disk-screen-").FullName;
        try
        {
            string database = Path.Join(directory, "x.sqlite");
            Choose("q", "-d", "--db", database);

            (int exitCode, string output, string error) = machine.Run("-np", "--db", database, "-r", "/work/t");

            Assert.AreEqual(string.Empty, error);
            Assert.AreEqual(0, exitCode);
            StringAssert.Contains(output, "/.h");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private string Choose(string lastKeys, params string[] arguments)
    {
        machine.Terminal.Keys = "\r";
        machine.Terminal.LaterSteps.Enqueue(new(ScanShown, lastKeys));
        Assert.AreEqual(0, machine.Run(arguments).ExitCode);
        return machine.Terminal.Written;
    }
}
