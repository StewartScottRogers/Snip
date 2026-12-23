using Snip.Command.Abstractions;
using Snip.Gdu.Report.Devices;

namespace Snip.Gdu;

/// <summary><c>snip disk --show-disks</c>, each answer as gdu 6.0.0 gave it, on Linux for tmpfs mounts under these made-up names.</summary>
[TestClass]
public sealed class GduShowDisksTests
{
    private const string Heading = "       Device      Size      Used      Free Used% Mount point\n";

    private static readonly Dictionary<string, DiskCapacity> Capacities = new()
    {
        ["/m/one"] = new(10485760, 6815744),
        ["/m/with space"] = new(102400, 0),
    };

    private static readonly LinuxMountedDiskReader TwoDisks = new(
        _ => "337 457 0:50 / /m/one rw - tmpfs /dev/made-up1 rw\n338 457 0:51 / /m/with\\040space rw - tmpfs /dev/x rw\n339 457 0:52 / /proc rw - proc proc rw\n",
        mountPoint => new DiskCapacityReading(Capacities[mountPoint], null));

    [TestMethod]
    [DataRow("-d")]
    [DataRow("--show-disks", "-n")]
    [DataRow("-d", "-npc")]
    [DataRow("-d", "-s")]
    [DataRow("-d", "-t", "3")]
    [DataRow("-d", "-x", "-A", "--exclusive-size", "--archive-browsing")]
    [DataRow("-d", "nosuch")]
    [DataRow("-d", "t/a", "t/c")]
    public void Run_ShowDisks_PrintsTheTableWhateverIsNamed(params string[] arguments)
    {
        AssertPrints(
            Heading
            + "/dev/made-up1  10.0 MiB   3.5 MiB   6.5 MiB   35% /m/one\n"
            + "       /dev/x 100.0 KiB 100.0 KiB       0 B  100% /m/with space\n",
            new GduTestMachine { MountedDisks = TwoDisks },
            arguments);
    }

    [TestMethod]
    [DataRow("   10.5 MB    3.7 MB    6.8 MB   35% /m/one\n", "  102.4 kB  102.4 kB       0 B  100% /m/with space\n", "--si")]
    [DataRow("  10485760   3670016   6815744   35% /m/one\n", "    102400    102400         0  100% /m/with space\n", "--no-prefix")]
    public void Run_ShowDisksWithASizeOption_ShowsSizesAsTheListingDoes(string first, string second, string option)
    {
        AssertPrints(
            Heading + "/dev/made-up1" + first + "       /dev/x" + second,
            new GduTestMachine { MountedDisks = TwoDisks },
            "-d",
            option);
    }

    [TestMethod]
    public void Run_ShowDisksWithBlockSize_CountsBlocks()
    {
        GduTestMachine machine = new() { MountedDisks = TwoDisks };
        machine.Variables["BLOCK_SIZE"] = "kB";

        AssertPrints(
            Heading
            + "/dev/made-up1   10486kB    3671kB    6816kB   35% /m/one\n"
            + "       /dev/x     103kB     103kB       0kB  100% /m/with space\n",
            machine,
            "-d");
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void Run_ShowDisksOnWindows_PrintsGdusErrorAndExitsOne(bool outputIsTerminal)
    {
        GduTestMachine machine = new(windows: true) { OutputIsTerminal = outputIsTerminal, MountedDisks = new UnsupportedMountedDiskReader() };

        AssertFails("loading mount points: Only Linux platform is supported for listing devices", machine, "-d");
    }

    [TestMethod]
    [DataRow("loading mount points: permission denied", "-d")]
    [DataRow("--output-file and --show-disks cannot be used at once", "-d", "-o", "-")]
    [DataRow("--show-disks and --input-file cannot be used at once", "-d", "-f", "x")]
    [DataRow("error parsing regexp: missing closing ): `(`", "-d", "-I", "(")]
    public void Run_ShowDisksThatCannotBe_PrintsGdusErrorAndNoHeading(string message, params string[] arguments)
    {
        LinuxMountedDiskReader refused = new(
            _ => "337 457 0:50 / /p/q rw - tmpfs /dev/hidden rw\n", _ => new DiskCapacityReading(default, "permission denied"));

        AssertFails(message, new GduTestMachine { MountedDisks = refused }, arguments);
    }

    /// <summary>gdu empties the database before it lists the disks, and scans nothing into it.</summary>
    [TestMethod]
    public void Run_ShowDisksWithDb_LeavesADatabaseWithoutAnAnalysis()
    {
        string directory = Directory.CreateTempSubdirectory("snip-gdu-disks-").FullName;
        try
        {
            string database = Path.Join(directory, "x.sqlite");
            GduTestMachine machine = new() { MountedDisks = TwoDisks };
            Assert.AreEqual(0, machine.Run("-np", "--db", database, "t").ExitCode);

            StringAssert.StartsWith(machine.Run("-d", "--db", database).Output, Heading);

            AssertFails("reading stored analysis: the database holds no analysis of /work/t", machine, "-np", "--db", database, "-r", "t");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void Run_ShowDisksAtATerminal_IsNotYetPortedWithoutNonInteractive()
    {
        GduTestMachine machine = new() { OutputIsTerminal = true, MountedDisks = TwoDisks };

        (int exitCode, string output, string error) = machine.Run("-d");

        Assert.AreEqual(SnipExitCodes.UsageError, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("snip disk: not yet ported from gdu.\n", error.ReplaceLineEndings("\n"));
        StringAssert.StartsWith(machine.Run("-d", "-n").Output, Heading);
    }

    private static void AssertPrints(string expected, GduTestMachine machine, params string[] arguments)
    {
        (int exitCode, string output, string error) = machine.Run(arguments);

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(expected, output);
        Assert.AreEqual(0, exitCode);
    }

    private static void AssertFails(string message, GduTestMachine machine, params string[] arguments)
    {
        (int exitCode, string output, string error) = machine.Run(arguments);

        Assert.AreEqual($"Error: {message}\n", error);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(1, exitCode);
    }
}
