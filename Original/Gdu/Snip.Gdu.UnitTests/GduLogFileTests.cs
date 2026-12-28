using System.Text.RegularExpressions;
using Snip.SideEffects;

namespace Snip.Gdu;

/// <summary>The lines of <c>--log-file</c> and their order, measured from gdu 6.0.0.</summary>
[TestClass]
public sealed class GduLogFileTests
{
    private const string Now = "time=2026-12-18T12:00:00.000Z";
    private const string Info = Now + " level=INFO msg=";
    private const string Flags = Info + "\"runtime flags\" flags=...";
    private const string Settings = Info + "settings settings=...";

    // Each line of a run's standard output that the log wrote, the two long values cut.
    private static string[] LogLines(GduTestMachine machine, params string[] arguments) =>
    [
        .. machine.Run(["-l", "-", .. arguments]).Output.Split('\n')
            .Where(line => line.StartsWith("time=", StringComparison.Ordinal))
            .Select(line => Regex.Replace(line, " (flags|settings)=\"\\{.*", " $1=...")),
    ];

    [TestMethod]
    public void Run_LogFile_HoldsGdusLinesAndTheListingIsPrinted()
    {
        using TemporaryDirectory directory = new();
        File.WriteAllText(directory["log.txt"], new string('x', 100000));

        (int exitCode, string output, string error) = new GduTestMachine().Run("-npa", "-l", directory["log.txt"], "t");

        string[] lines = File.ReadAllLines(directory["log.txt"]);
        Assert.AreEqual((0, string.Empty), (exitCode, error));
        Assert.IsFalse(output.Contains("time=", StringComparison.Ordinal));
        Assert.HasCount(3, lines);
        StringAssert.StartsWith(lines[0], Info + "\"runtime flags\" flags=\"{Style:{");
        StringAssert.Contains(lines[0], " NonInteractive:true ");
        StringAssert.StartsWith(lines[1], Info + "settings settings=\"{Scan:{");
        Assert.AreEqual(Info + "analyzing path=/work/t", lines[2]);
    }

    [TestMethod]
    public void Run_LogToStandardOutput_ComesBeforeTheListing()
    {
        string output = new GduTestMachine().Run("-npa", "-l", "-", "t").Output;

        StringAssert.StartsWith(output, "time=");
        StringAssert.EndsWith(output, "/c\n");
        CollectionAssert.AreEqual(new[] { Flags, Settings, Info + "analyzing path=/work/t" }, LogLines(new GduTestMachine(), "-np", "t"));
    }

    [TestMethod]
    public void Run_LogOfSeveralRoots_NamesThemTogether()
    {
        CollectionAssert.AreEqual(new[] { Flags, Settings, Info + "analyzing paths=\"[/work/t/a /work/t/c]\"" }, LogLines(new GduTestMachine(), "-np", "t/a", "t/c"));
    }

    [TestMethod]
    public void Run_LogOfAnExport_NamesTheRoot()
    {
        CollectionAssert.AreEqual(new[] { Flags, Settings, Info + "analyzing path=/work/t" }, LogLines(new GduTestMachine(), "-np", "-o", "-", "t"));
    }

    [TestMethod]
    [DataRow("2", 2)]
    [DataRow("300", 4)]
    public void Run_LogWithMaxCores_GivesTheCoresUsedOfThisMachine(string maxCores, int cores)
    {
        CollectionAssert.AreEqual(new[] { $"{Info}\"max cores\" cores={cores}" }, LogLines(new GduTestMachine(), "-m", maxCores, "-v"));
        Assert.IsEmpty(LogLines(new GduTestMachine(), "-m", "-3", "-v"));
    }

    [TestMethod]
    public void Run_LogOfFilters_NamesWhatIsLeftOut()
    {
        GduTestMachine machine = new();
        machine.Disk.MountPoints.AddRange(["/", "/work/t/c"]);

        CollectionAssert.AreEquivalent(
            new[]
            {
                Flags,
                Info + "\"ignoring mount points\" paths=[/work/t/c]",
                Settings,
                Info + "analyzing path=/work/t",
                Info + "\"directory ignored\" path=/work/t/.h",
                Info + "\"directory ignored\" path=/work/t/c",
                Info + "\"file excluded by type filter\" name=two.json",
            },
            LogLines(machine, "-np", "-x", "-H", "-T", "txt", "t"));
        CollectionAssert.Contains(LogLines(new GduTestMachine(), "-np", "-E", "json", "t"), Info + "\"file ignored by type\" name=two.json");
    }

    [TestMethod]
    public void Run_LogOfNoCross_NamesADirectoryOnAnotherDevice()
    {
        GduTestMachine machine = new();
        machine.Disk.OnDevice("/work/t", 1).OnDevice("/work/t/a", 1).OnDevice("/work/t/c", 2);

        CollectionAssert.Contains(LogLines(machine, "-np", "-x", "t"), Info + "\"directory ignored, on another filesystem\" path=/work/t/c");
    }

    [TestMethod]
    public void Run_LogOfAnUnreadableDirectory_WarnsWithGosError()
    {
        GduTestMachine machine = new();
        machine.Disk.MakeUnreadable("/work/t/c", "permission denied");

        CollectionAssert.Contains(LogLines(machine, "-np", "t"), $"{Now} level=WARN msg=reading path=/work/t/c err=\"open /work/t/c: permission denied\"");
    }

    // Measured: gdu logs a file that -T leaves out only when its name has an extension.
    [TestMethod]
    public void Run_LogOfATypeFilter_LeavesOutAFileWithoutAnExtension()
    {
        GduTestMachine machine = new();
        machine.Disk.AddFile("/work/t/c/plain", 1).AddFile("/work/t/c/dot.", 1);

        string[] lines = LogLines(machine, "-np", "-T", "txt", "t/c");

        CollectionAssert.AreEquivalent(
            new[] { Info + "\"file excluded by type filter\" name=x.yaml", Info + "\"file excluded by type filter\" name=dot." },
            lines.Where(line => line.Contains("filter", StringComparison.Ordinal)).ToArray());
    }

    // Measured on gdu 6.0.0 for Linux with directories named d + FF and closed + FF (ADR-0454).
    [TestMethod]
    public void Run_LogOfNamesThatAreNotUtf8_WritesTheirBytesAsGoQuotesThem()
    {
        GduTestMachine machine = new();
        machine.Disk.AddDirectory("/work/n").AddDirectory("/work/n/d\uDCFF").AddDirectory("/work/n/closed\uDCFF").MakeUnreadable("/work/n/closed\uDCFF", "permission denied");

        string[] lines = LogLines(machine, "-np", "-i", "/work/n/d\uDCFF", "n");

        CollectionAssert.Contains(lines, Info + "\"directory ignored\" path=\"/work/n/d\\xff\"");
        CollectionAssert.Contains(lines, $"{Now} level=WARN msg=reading path=\"/work/n/closed\\xff\" err=\"open /work/n/closed\\xff: permission denied\"");
    }

    [TestMethod]
    public void Run_LogOfConfigFiles_HoldsTheirErrorsAndWarnings()
    {
        GduTestMachine machine = new();
        machine.ConfigFiles.Files["u.yaml"] = "bogus: 1\n";

        Assert.AreEqual(
            $"{Now} level=ERROR msg=\"reading config file\" err=\"x.yaml: open x.yaml: no such file or directory\"",
            LogLines(new GduTestMachine(), "-v", "--config-file", "x.yaml")[0]);
        Assert.AreEqual(
            $"{Now} level=WARN msg=\"u.yaml: ignoring unknown settings: bogus (line 1)\"",
            LogLines(machine, "-v", "--config-file", "u.yaml")[0]);
    }

    [TestMethod]
    public void Run_LogOfAFailedRun_HoldsTheStepsBeforeIt()
    {
        CollectionAssert.AreEqual(new[] { Flags }, LogLines(new GduTestMachine(), "-np", "t", "t/a"));
        CollectionAssert.AreEqual(new[] { Flags, Settings }, LogLines(new GduTestMachine(), "-np", "nosuch"));
        CollectionAssert.AreEqual(new[] { Flags, Settings }, LogLines(new GduTestMachine(), "-np", "-f", "nosuch"));
    }

    [TestMethod]
    public void Run_LogOfAStoredScan_SaysItIsRead()
    {
        using TemporaryDirectory directory = new();
        new GduTestMachine().Run("-np", "--db", directory["x.sqlite"], "t");

        CollectionAssert.AreEqual(
            new[] { Flags, Settings, Info + "\"reading stored analysis\" path=/work/t" },
            LogLines(new GduTestMachine(), "-np", "-r", "--db", directory["x.sqlite"], "t"));
    }

    [TestMethod]
    public void Run_LogOfTheTerminalUi_NamesTheRootAsTheListingDoes()
    {
        GduTestMachine machine = new() { OutputIsTerminal = true };

        CollectionAssert.AreEqual(new[] { Flags, Settings, Info + "analyzing path=/work/t" }, LogLines(machine, "--no-confirm-quit", "t"));
    }

    [TestMethod]
    public void Run_LogFileInADirectoryThatIsNotThere_IsGdusError()
    {
        using TemporaryDirectory directory = new();
        string path = directory["no/log.txt"];

        Assert.AreEqual((1, string.Empty, $"Error: opening log file: open {path}: no such file or directory\n"), new GduTestMachine().Run("-np", "-l", path, "t"));
    }

    [TestMethod]
    public void Run_LogFileRefused_LeavesNothingBehindEvenFromTheConfigFile()
    {
        using TemporaryDirectory directory = new();
        GduTestMachine machine = new();
        machine.ConfigFiles.Files["c.yaml"] = $"log-file: '{directory["log.txt"]}'\n";
        using SideEffectRefusalScope refusing = SideEffectGate.StartRefusing();

        Assert.ThrowsExactly<SideEffectRefusedException>(() => machine.Run("-np", "-l", directory["log.txt"], "t"));
        Assert.ThrowsExactly<SideEffectRefusedException>(() => machine.Run("-np", "--config-file", "c.yaml", "t"));

        Assert.IsEmpty(Directory.GetFileSystemEntries(directory.Path));
        Assert.AreEqual(0, machine.Run("-np", "-l", "-", "t").ExitCode);
    }

    [TestMethod]
    public void WriteIfPossible_FullDiskOrClosedLog_LetsTheRunGoOn()
    {
        using FullDiskStream full = new();
        MemoryStream closed = new();
        closed.Dispose();

        GduLogFile.WriteIfPossible(full, "x");
        GduLogFile.WriteIfPossible(closed, "x");

        Assert.AreEqual(0, full.Length);
    }
}
