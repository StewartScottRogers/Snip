using Snip.Command.Abstractions;
using Snip.Gdu.Report.Json;
using Snip.Gdu.Scanner.ExclusiveUsage;

namespace Snip.Gdu;

[TestClass]
public sealed class GduCommandTests
{
    private const string ListingOfT = "    5.9 KiB /a\n      300 B /.h\n        1 B /c\n";
    private const string LargestFirst = "mid f10 f2 /many tiny";
    private const string SmallestFirst = "tiny /many f2 f10 mid";

    [TestMethod]
    public void Command_NamesItsSubcommandUpstreamAndHelp()
    {
        GduCommand command = new();

        Assert.AreEqual("disk", command.Name);
        Assert.IsFalse(string.IsNullOrWhiteSpace(command.Summary));
        Assert.AreEqual("gdu", command.Upstream.Name);
        Assert.AreEqual(new Uri("https://github.com/dundee/gdu"), command.Upstream.Repository);
        Assert.IsTrue(command.IsPorted);
        StringAssert.StartsWith(command.AiHelp, "## snip disk (gdu 6.0.0)");
        StringAssert.Contains(command.AiHelp, "Exit codes:");
        StringAssert.Contains(command.AiHelp, "Keys not yet ported, which only say so:\n  - `");
    }

    [TestMethod]
    public void Run_NullInvocation_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new GduCommand().Run(null!));
    }

    [TestMethod]
    public void Run_OnThisMachineWithVersion_PrintsGdusThreeVersionLines()
    {
        using StringWriter output = new();
        using StringWriter error = new();

        int exitCode = new GduCommand().Run(new SnipInvocation(["--version"], TextReader.Null, output, error, CancellationToken.None));

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("Version:\t v6.0.0\nBuilt time:\t Mon Dec  7 09:09:20 PM UTC 2026\nBuilt user:\t runner\n", output.ToString());
        Assert.AreEqual(string.Empty, error.ToString());
    }

    [TestMethod]
    [DataRow("-npa", "t")]
    [DataRow("-n", "-a", "t")]
    [DataRow("-npau", "t")]
    [DataRow("-npac", "--collapse-path", "-B", "-M", "t")]
    [DataRow("-npa", "t", "t")]
    [DataRow("--sequential", "-m", "2", "-npa", "t")]
    public void Run_FixtureT_ListsItsChildrenLargestFirst(params string[] arguments)
    {
        (int exitCode, string output, string error) = new GduTestMachine().Run(arguments);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(ListingOfT, output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    [DataRow("    6.2 KiB /t\n", "-npa")]
    [DataRow("  6.2 KiB t\n", "-npsa", "t")]
    [DataRow("   11.7 KiB /a\n      600 B /.h\n        2 B /c\n", "-np", "t")]
    [DataRow("       6000 /a\n        300 /.h\n          1 /c\n", "-npa", "--no-prefix", "t")]
    [DataRow("     6.0 kB /a\n      300 B /.h\n        1 B /c\n", "-npa", "--si", "t")]
    [DataRow("    5.9 KiB /a\n    0.3 KiB /.h\n    0.0 KiB /c\n", "-npak", "t")]
    [DataRow("    5.9 KiB           3 /a\n      300 B           1 /.h\n        1 B           1 /c\n", "-npaC", "t")]
    [DataRow("        1 B /c\n      300 B /.h\n    5.9 KiB /a\n", "-npa", "--reverse-sort", "t")]
    [DataRow("    5.9 KiB /a\n        1 B /c\n", "-npaH", "t")]
    [DataRow("    5.9 KiB /a\n        1 B /c\n", "-npa", "-I", "/work/t/\\.h", "t")]
    [DataRow("    5.9 KiB /a\n", "-npa", "--min-size", "500", "t")]
    [DataRow("  4.9 KiB /work/t/a/b/two.json\n   1000 B /work/t/a/one.txt\n", "-npa", "-t", "2", "t")]
    [DataRow("  6.2 KiB /work/t\n  5.9 KiB /work/t/a\n    300 B /work/t/.h\n      1 B /work/t/c\n", "-npa", "--depth", "1", "t")]
    [DataRow("    5.9 KiB /work/t/a\n        1 B /work/t/c\n", "-npa", "t/a", "t/c")]
    [DataRow("   1000 B one.txt\n", "-npa", "t/a/one.txt")]
    [DataRow("", "-npa", "--since", "2030-01-01", "t/a/one.txt")]
    [DataRow("   1000 B one.txt\n", "-npa", "--since", "2020-01-01", "t/a/one.txt")]
    public void Run_ListingOptions_PrintWhatGduPrints(string expected, params string[] arguments)
    {
        (int exitCode, string output, string error) = new GduTestMachine().Run(arguments);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(expected, output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    [DataRow("-np")]
    [DataRow("-np", "")]
    [DataRow("-np", "t", "")]
    public void Run_RootThatCannotBeMadeAbsolute_PrintsWhyAndExits1(params string[] arguments)
    {
        GduTestMachine machine = new();
        machine.Disk.AbsolutePathRefusal = "getwd: no such file or directory";

        Assert.AreEqual((1, string.Empty, "Error: getwd: no such file or directory\n"), machine.Run(arguments));
    }

    [TestMethod]
    [DataRow("unknown flag: --bogus", "--bogus")]
    [DataRow("stat /work/nosuch: no such file or directory", "-np", "nosuch")]
    [DataRow("directory /work/t/c is nested in /work/t, scanning both would count it twice", "-np", "t", "t/c")]
    [DataRow("--interactive and --non-interactive cannot be used at once", "-np", "--interactive", "t")]
    [DataRow("unknown JSON output attribute \"bogus\"", "-np", "--output-attrs", "bogus", "-o", "-", "t")]
    [DataRow("invalid time filter: invalid --since value: invalid time value \"bad\". Use RFC3339 timestamp or YYYY-MM-DD", "-np", "--since", "bad", "t")]
    [DataRow("open /nowhere/ignore.txt: no such file or directory", "-np", "-X", "/nowhere/ignore.txt", "t")]
    [DataRow("scanning dir: exporting a file is not supported: /work/t/a/one.txt", "-np", "-o", "-", "t/a/one.txt")]
    [DataRow("stat /work/nosuch: no such file or directory", "-np", "-o", "-", "nosuch")]
    [DataRow("opening input file: open in.json: no such file or directory", "-np", "-f", "in.json")]
    public void Run_Error_PrintsGdusErrorLineAndExitsOne(string message, params string[] arguments)
    {
        (int exitCode, string output, string error) = new GduTestMachine().Run(arguments);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual($"Error: {message}\n", error);
    }

    [TestMethod]
    [DataRow("-D", "gdu.badger", "t")]
    public void Run_OptionNotYetPorted_ReportsNotYetPorted(params string[] arguments)
    {
        (int exitCode, string output, string error) = new GduTestMachine().Run(arguments);

        Assert.AreEqual(SnipExitCodes.UsageError, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("snip disk: not yet ported from gdu.\n", error.ReplaceLineEndings("\n"));
    }

    [TestMethod]
    [DataRow("--self-update", "--self-update")]
    [DataRow("--self-update", "--self-update", "--write-config")]
    [DataRow("--web", "--web", "t")]
    [DataRow("--web", "--web", "--enable-profiling", "--archive-browsing", "t")]
    [DataRow("--enable-profiling", "--enable-profiling", "t")]
    public void Run_OptionNeedingTheNetwork_IsRefusedByDesign(string refused, params string[] arguments)
    {
        (int exitCode, string output, string error) = new GduTestMachine().Run(arguments);

        Assert.AreEqual(SnipExitCodes.UsageError, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual($"snip disk: {refused} is not supported, by design: Snip never touches the network.\n", error.ReplaceLineEndings("\n"));
    }

    [TestMethod]
    public void Run_ExclusiveSizeOnWindows_IsIgnoredAsGduIgnoresIt()
    {
        (int exitCode, string output, _) = new GduTestMachine(windows: true).Run("-npa", "--exclusive-size", "t");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(ListingOfT, output);
    }

    [TestMethod]
    public void Run_OutputIsATerminalWithNonInteractive_PrintsTheListing()
    {
        GduTestMachine machine = new() { OutputIsTerminal = true };

        (int exitCode, string output, _) = machine.Run("-nac", "t");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("\r" + new string(' ', 100) + "\r" + ListingOfT, output);
    }

    [TestMethod]
    public void Run_Help_PrintsGdusHelpWithTheMachinesProcessorCount()
    {
        (int exitCode, string output, string error) = new GduTestMachine().Run("-np", "--help", "t");

        Assert.AreEqual(0, exitCode);
        StringAssert.StartsWith(output, "Pretty fast disk usage analyzer written in Go.\n");
        StringAssert.Contains(output, "Set max cores that Gdu will use, at most 4; 0 leaves it to Go");
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void Run_ConfigFileMissing_PrintsGdusConfigMessageAndCarriesOn()
    {
        (int exitCode, string output, string error) = new GduTestMachine().Run("--config-file", "/missing.yaml", "-npa", "t");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(ListingOfT, output);
        Assert.AreEqual("gdu: ignoring the config file: /missing.yaml: open /missing.yaml: no such file or directory\n", error);
    }

    [TestMethod]
    public void Run_ShowSymlinkTarget_ListsALinkAsNameArrowAndTarget()
    {
        GduTestMachine machine = new();
        machine.Disk.AddDirectory("/work/v").AddLink("/work/v/up", "../real.txt");

        (int exitCode, string output, string error) = machine.Run("-npa", "--show-symlink-target", "v");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("@      11 B up -> ../real.txt\n", output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void Run_LinkToAFileAsTheRoot_ListsTheFilesSizeUnderTheLinksName()
    {
        GduTestMachine machine = new();
        machine.Disk.AddDirectory("/work/v").AddFile("/work/v/real.txt", 100).AddLink("/work/v/rel", "/work/v/real.txt");

        (int exitCode, string output, string error) = machine.Run("-npa", "v/rel");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("    100 B rel\n", output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void Run_ShowAnnexedSizeWithFollowSymlinks_CountsTheSizeInTheKeyOfAnAbsentFile()
    {
        GduTestMachine machine = new();
        machine.Disk.AddDirectory("/work/v").AddLink("/work/v/gone", "../.git/annex/objects/E-s967858083--x");

        (int exitCode, string output, string error) = machine.Run("-npaLA", "v");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("@ 923.0 MiB gone\n", output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void Run_ExclusiveSize_ListsAndExportsTheBytesEachFileAloneUses()
    {
        GduTestMachine machine = new() { NewSharedUsageMeter = () => new HalfSharedMeter() };

        Assert.AreEqual("       6000 /a\n        300 /.h\n          1 /c\n", machine.Run("-np", "--no-prefix", "--exclusive-size", "t").Output);
        Assert.AreEqual("      12000 /a\n        600 /.h\n          2 /c\n", machine.Run("-np", "--no-prefix", "t").Output);
        StringAssert.Contains(machine.Run("-np", "-o", "-", "--exclusive-size", "t/c").Output, "{\"name\":\"x.yaml\",\"asize\":1,\"dsize\":1,\"shsize\":1,\"mtime\":");
        Assert.DoesNotContain("shsize", machine.Run("-np", "-o", "-", "--output-attrs", "dsize", "--exclusive-size", "t/c").Output);
    }

    /// <summary>gdu asks the time filter about a file given as the root, never about a link to a directory.</summary>
    [TestMethod]
    public void Run_LinkToADirectoryAsTheRootWithATimeFilter_StillListsIt()
    {
        GduTestMachine machine = new();
        machine.Disk.AddLink("/work/tl", "/work/t");

        (int exitCode, string output, _) = machine.Run("-npas", "--since", "2021-01-01", "tl");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("    512 B tl\n", output);
    }

    [TestMethod]
    public void Run_FollowSymlinksWithABrokenLink_ReportsItOnStandardErrorAndLeavesItOut()
    {
        GduTestMachine machine = new();
        machine.Disk.AddDirectory("/work/v").AddFile("/work/v/real.txt", 100).AddLink("/work/v/broken", "nothere.txt");

        (int exitCode, string output, string error) = machine.Run("-npaL", "v");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("      100 B real.txt\n", output);
        Assert.AreEqual("gdu: cannot access '/work/v/broken': No such file or directory\n", error);
    }

    [TestMethod]
    public void Run_ConfigFileSetsAnOption_ListsWithIt()
    {
        GduTestMachine machine = new();
        machine.ConfigFiles.Files["/c.yaml"] = "show-apparent-size: true\nno-prefix: true\n";

        (int exitCode, string output, _) = machine.Run("--config-file", "/c.yaml", "-np", "t");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("       6000 /a\n        300 /.h\n          1 /c\n", output);
    }

    [TestMethod]
    [DataRow("", LargestFirst)]
    [DataRow("sorting: {by: size}", LargestFirst)]
    [DataRow("sorting: {by: size, order: asc}", SmallestFirst)]
    [DataRow("sorting: {by: size, order: desc}", LargestFirst)]
    [DataRow("sorting: {order: asc}", SmallestFirst)]
    [DataRow("sorting: {order: desc}", LargestFirst)]
    [DataRow("sorting: {by: name}", "tiny mid /many f10 f2")]
    [DataRow("sorting: {by: name, order: asc}", "f2 f10 /many mid tiny")]
    [DataRow("sorting: {by: name, order: desc}", "tiny mid /many f10 f2")]
    [DataRow("sorting: {by: name, order: ASC}", "tiny mid /many f10 f2")]
    [DataRow("sorting: {by: name, order: up}", "tiny mid /many f10 f2")]
    [DataRow("sorting: {by: mtime}", "tiny /many f10 f2 mid")]
    [DataRow("sorting: {by: mtime, order: asc}", "mid f2 f10 /many tiny")]
    [DataRow("sorting: {by: mtime, order: desc}", "tiny /many f10 f2 mid")]
    [DataRow("sorting: {by: itemCount}", "/many tiny mid f10 f2")]
    [DataRow("sorting: {by: itemCount, order: asc}", "f2 f10 mid tiny /many")]
    [DataRow("sorting: {by: itemCount, order: desc}", "/many tiny mid f10 f2")]
    [DataRow("sorting: {by: nosuch}", LargestFirst)]
    [DataRow("sorting: {by: nosuch, order: asc}", SmallestFirst)]
    [DataRow("sorting: {by: nosuch, order: desc}", LargestFirst)]
    [DataRow("sorting: {by: Name}", LargestFirst)]
    public void Run_SortingInTheConfigFile_OrdersTheListingWhichReverseSortTurnsRound(string configuration, string expected)
    {
        Assert.AreEqual(expected, NamesListed(configuration, "-np", "s"));
        Assert.AreEqual(string.Join(' ', expected.Split(' ').Reverse()), NamesListed(configuration, "-np", "--reverse-sort", "s"));
    }

    [TestMethod]
    [DataRow("/work/s /work/s/f2 /work/s/f10 /work/s/many /work/s/many/m1 /work/s/many/m2 /work/s/mid /work/s/tiny", "--depth", "2")]
    [DataRow("/work/s/mid /work/s/f10 /work/s/f2", "--top", "3")]
    [DataRow("/work/s/mid /work/s/f10 /work/s/f2", "--top", "3", "--reverse-sort")]
    [DataRow("s", "--summarize")]
    public void Run_SortingInTheConfigFile_OrdersEachLevelOfDepthButNotTheTopFiles(string expected, params string[] arguments)
    {
        Assert.AreEqual(expected, NamesListed("sorting: {by: name, order: asc}", ["-np", .. arguments, "s"]));
    }

    [TestMethod]
    public void Run_ReverseSortInTheConfigFile_TurnsItsSortingRoundUnlessTheOptionSaysNo()
    {
        const string Configuration = "reverse-sort: true\nsorting: {by: name, order: asc}\n";

        Assert.AreEqual("tiny mid /many f10 f2", NamesListed(Configuration, "-np", "s"));
        Assert.AreEqual("f2 f10 /many mid tiny", NamesListed(Configuration, "-np", "--reverse-sort=false", "s"));
    }

    [TestMethod]
    public void Run_UnreadableDirectory_ReportsItOnStandardErrorAndListsTheRest()
    {
        GduTestMachine machine = new();
        machine.Disk.MakeUnreadable("/work/t/c", "permission denied");

        (int exitCode, string output, string error) = machine.Run("-npa", "t");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("    5.9 KiB /a\n!     512 B /c\n      300 B /.h\n", output);
        Assert.AreEqual("gdu: cannot read directory '/work/t/c': Permission denied\n", error);
    }

    [TestMethod]
    public void Run_OutputFileDash_WritesGdusJsonExportToStandardOutput()
    {
        (int exitCode, string output, string error) = new GduTestMachine().Run("-np", "-o", "-", "t/c");

        Assert.AreEqual(0, exitCode);
        StringAssert.StartsWith(output, $"[1,2,{{\"progname\":\"gdu\",\"progver\":\"v6.0.0\",\"timestamp\":{GduTestMachine.Now.ToUnixTimeSeconds()}}},\n[{{\"name\":\"/work/t/c\"");
        StringAssert.Contains(output, "{\"name\":\"x.yaml\",\"asize\":1,\"dsize\":2,");
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    [DataRow("[{\"name\":\"/work/t\",\"gdu_asize\":6301,\"items\":9}\n]]\n", "-s")]
    [DataRow("[{\"name\":\"/work/t\",\"gdu_asize\":5000,\"items\":4},\n[{\"name\":\"a\",\"gdu_asize\":5000,\"items\":3},\n[{\"name\":\"b\",\"gdu_asize\":5000,\"items\":2},\n{\"name\":\"two.json\",\"asize\":5000}]]]]\n", "-t", "1")]
    [DataRow("[{\"name\":\"/work/t\",\"gdu_asize\":6301,\"items\":9},\n[{\"name\":\"a\",\"gdu_asize\":6000,\"items\":4}\n],\n[{\"name\":\".h\",\"gdu_asize\":300,\"items\":2}\n],\n[{\"name\":\"c\",\"gdu_asize\":1,\"items\":2}\n]]]\n", "--depth", "1")]
    public void Run_OutputFileWithAListingCut_ExportsTheSamePartAsGdu(string expected, params string[] cut)
    {
        (int exitCode, string output, string error) = new GduTestMachine().Run(["-np", "-o", "-", "--output-attrs", "asize,items", .. cut, "t"]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(expected, output[(output.IndexOf('\n') + 1)..]);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void Run_OutputFile_WritesTheExportThereAndPrintsNothing()
    {
        string directory = Directory.CreateTempSubdirectory("snip-gdu-export-").FullName;
        try
        {
            string path = Path.Join(directory, "out.json");

            (int exitCode, string output, string error) = new GduTestMachine().Run("-np", "-o", path, "t/c");

            Assert.AreEqual(0, exitCode);
            Assert.AreEqual(string.Empty, output + error);
            StringAssert.StartsWith(File.ReadAllText(path), "[1,2,{\"progname\":\"gdu\"");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void Run_OutputFileInAMissingDirectory_FailsBeforeTheScan()
    {
        string path = Path.Join(Path.GetTempPath(), "snip-gdu-no-such-directory", "out.json");

        (int exitCode, _, string error) = new GduTestMachine().Run("-np", "-o", path, "nosuch");

        Assert.AreEqual(1, exitCode);
        StringAssert.StartsWith(error, "Error: opening output file: open ");
    }

    [TestMethod]
    public void Run_InputFileDash_ListsTheExportReadFromStandardInput()
    {
        GduTestMachine machine = new();
        string export = machine.Run("-np", "-o", "-", "t").Output;

        (int exitCode, string output, string error) = machine.RunWithInput(export, "-npa", "-f", "-");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(ListingOfT, output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void Run_InputFile_ListsTheExportReadFromIt()
    {
        GduTestMachine machine = new();
        string export = machine.Run("-np", "-o", "-", "t").Output;
        machine.OpenAnalysisFile = (_, windows) => new JsonAnalysisInput(true, () => JsonAnalysisReader.Read(export, windows));

        (int exitCode, string output, _) = machine.Run("-npa", "-f", "in.json");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(ListingOfT, output);
    }

    [TestMethod]
    public void Run_InputNotJson_PrintsGdusReadingAnalysisError()
    {
        (int exitCode, _, string error) = new GduTestMachine().RunWithInput("x", "-np", "-f", "-");

        Assert.AreEqual(1, exitCode);
        StringAssert.StartsWith(error, "Error: reading analysis: ");
    }

    [TestMethod]
    public void Run_CompletionBash_PrintsCobrasBashScript()
    {
        (int exitCode, string output, _) = new GduTestMachine().Run("completion", "bash");

        Assert.AreEqual(0, exitCode);
        StringAssert.StartsWith(output, "# bash completion V2 for gdu");
    }

    private sealed class HalfSharedMeter : ISharedUsageMeter
    {
        public UsageSplit? Measure(string path, long diskUsage) => new(diskUsage / 2, diskUsage / 2);
    }

    // The names snip disk lists, in order, of a directory whose order differs under every key, with files that tie on all but the name.
    private static string NamesListed(string configuration, params string[] arguments)
    {
        GduTestMachine machine = new();
        machine.ConfigFiles.Files["/c.yaml"] = configuration;
        machine.Disk
            .AddDirectory("/work/s")
            .AddFile("/work/s/f2", 500, InMemoryScanFileSystem.Epoch.AddDays(2))
            .AddFile("/work/s/f10", 500, InMemoryScanFileSystem.Epoch.AddDays(2))
            .AddFile("/work/s/mid", 3000, InMemoryScanFileSystem.Epoch.AddDays(1))
            .AddFile("/work/s/tiny", 1, InMemoryScanFileSystem.Epoch.AddDays(4))
            .AddDirectory("/work/s/many", modified: InMemoryScanFileSystem.Epoch.AddDays(3))
            .AddFile("/work/s/many/m1", 10)
            .AddFile("/work/s/many/m2", 10);

        (int exitCode, string output, string error) = machine.Run(["--config-file", "/c.yaml", .. arguments]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(string.Empty, error);
        return string.Join(' ', output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => line[(line.LastIndexOf(' ') + 1)..]));
    }
}
