namespace Snip.Conformance.Gdu;

/// <summary>
/// Runs <c>snip disk</c> and the pinned gdu 6.0.0 on the same fixture, one case per row of the Listing and Errors
/// tables in Documentation/Product/Upstreams/Gdu.md, and compares exit code, standard output and standard error byte
/// for byte.
/// </summary>
/// <remarks>
/// Both programs are given <c>--config-file empty.yaml</c>, so the developer's own <c>.gdu.yaml</c> does not leak in.
/// Output goes to a pipe, so gdu runs non-interactively. Off Windows disk usage counts the blocks the file system
/// allocated (snip reads them with lstat on Linux and macOS, ADR-0142), so every case run on all platforms shows the apparent
/// size (<c>-a</c>). The rows Gdu.md measured without <c>-a</c>, and those whose stderr carries the operating system's
/// error text, were compared on Windows and on Linux (ext4) and run on those two only: macOS is unmeasured. Absolute
/// paths match because the harness runs both programs at the same path.
/// </remarks>
[TestClass]
[TestCategory("Integration")]
public sealed class GduDifferentialTests
{
    private const string EmptyConfigFile = "empty.yaml";

    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    // Gdu.md's fixtures t and u, w (empty directories and empty files, for the e flag), an empty config file, and an analysis exported by gdu 6.0.0 for -f.
    private static readonly FixtureTreeBuilder Fixture = new FixtureTreeBuilder()
        .AddFile(EmptyConfigFile, string.Empty)
        .AddFileOfSize("t/a/one.txt", 1000)
        .AddFileOfSize("t/a/b/two.json", 5000)
        .AddFileOfSize("t/c/x.yaml", 1)
        .AddFileOfSize("t/.h/h.txt", 300)
        .AddFileOfSize("u/f1023", 1023)
        .AddFileOfSize("u/f1024", 1024)
        .AddFileOfSize("u/f1536", 1536)
        .AddFileOfSize("u/f1048576", 1048576)
        .AddDirectory("w/e")
        .AddDirectory("w/f/inner")
        .AddFile("w/h/a.txt", "hi")
        .AddFile("w/many/z1", string.Empty)
        .AddFile("w/many/z2", string.Empty)
        .AddFile("w/many/z3", string.Empty)
        .AddFile(
            "import.json",
            "[1,2,{\"progname\":\"gdu\",\"progver\":\"v6.0.0\",\"timestamp\":1704164645},\n"
            + "[{\"name\":\"/somewhere/c\",\"gdu_asize\":1,\"gdu_dsize\":1,\"items\":2,\"mtime\":1704164645},\n"
            + "{\"name\":\"x.yaml\",\"asize\":1,\"dsize\":1,\"mtime\":1704164645}]]\n");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("-npa t")]
    [DataRow("-npa --no-prefix t")]
    [DataRow("-npsa t")]
    [DataRow("-npa -t 2 t")]
    [DataRow("-npa --top 0 t")]
    [DataRow("-npaC t")]
    [DataRow("-npa -H t")]
    [DataRow("-npa --si t")]
    [DataRow("-npak t")]
    [DataRow("-npa --reverse-sort t")]
    [DataRow("-npa --depth 2 t")]
    [DataRow("-npa -T json t")]
    [DataRow("-npa -E txt t")]
    [DataRow("-npa --min-size 500 t")]
    [DataRow("-npa t/a/one.txt")]
    [DataRow("-npa t/a t/c")]
    [DataRow("-npaM t/c")]
    [DataRow("-npa --since 2020-01-01 t/c")]
    [DataRow("-npa --collapse-path t")]
    [DataRow("-npa --show-symlink-target u")]
    [DataRow("-npa -m 99 t")]
    [DataRow("-npa u")]
    [DataRow("-npa --si u")]
    [DataRow("-npa w")]
    [DataRow("-npaC w")]
    [DataRow("-npa -E txt w")]
    public async Task Listing_ApparentSize_MatchesGdu(string commandLine) =>
        await AssertMatchesGduAsync(commandLine.Split(' '));

    [TestMethod]
    [OSCondition(OperatingSystems.Windows | OperatingSystems.Linux)]
    [DataRow("t")]
    [DataRow("-n t")]
    [DataRow("-np t")]
    [DataRow("-npu t")]
    [DataRow("-npc t")]
    [DataRow("-npB t")]
    [DataRow("-np t/a/one.txt")]
    [DataRow("-np t/a t/c")]
    [DataRow("-npM t/c")]
    [DataRow("-np --since 2020-01-01 t/c")]
    [DataRow("-np -m 99 t")]
    public async Task Listing_DiskUsage_MatchesGdu(string commandLine) =>
        await AssertMatchesGduAsync(commandLine.Split(' '));

    [TestMethod]
    public async Task IgnoreDirs_ApparentSize_LeavesTheAbsolutePathOut_MatchesGdu() =>
        await AssertMatchesGduAsync(fixtureRoot => ["-npa", "-i", Path.Combine(fixtureRoot, "t", "a"), "t"]);

    [TestMethod]
    [OSCondition(OperatingSystems.Windows | OperatingSystems.Linux)]
    public async Task IgnoreDirs_DiskUsage_LeavesTheAbsolutePathOut_MatchesGdu() =>
        await AssertMatchesGduAsync(fixtureRoot => ["-np", "-i", Path.Combine(fixtureRoot, "t", "a"), "t"]);

    [TestMethod]
    public async Task InputFile_PrintsTheImportedListing_MatchesGdu() =>
        await AssertMatchesGduAsync("-np", "-f", "import.json");

    [TestMethod]
    [DataRow("--bogus")]
    [DataRow("-t x t")]
    [DataRow("-np t t/c")]
    [DataRow("-np --max-age bad t")]
    [DataRow("-np --since bad t")]
    [DataRow("-np --interactive t")]
    [DataRow("-d -o - t")]
    [DataRow("-d -f import.json")]
    [DataRow("-np -I ( t")]
    [DataRow("-np -I a[b t")]
    [DataRow(@"-np -I a\q t")]
    [DataRow(@"-np -I (a)\1 t")]
    [DataRow("-np -I a(?=b) t")]
    [DataRow("-np -I a** t")]
    public async Task Error_PrintsOneLineAndExitsOne_MatchesGdu(string commandLine) =>
        await AssertMatchesGduAsync(commandLine.Split(' '));

    [TestMethod]
    [DataRow(@"-npa -I (?P<name>.*\Wb)$ t")]
    [DataRow(@"-npa -I (?i).*[/\\]A t")]
    public async Task IgnoreDirsPattern_Re2Syntax_LeavesTheMatchingDirectoriesOut_MatchesGdu(string commandLine) =>
        await AssertMatchesGduAsync(commandLine.Split(' '));

    [TestMethod]
    [OSCondition(OperatingSystems.Windows | OperatingSystems.Linux)]
    [DataRow("-np nosuch")]
    [DataRow("-np -f nosuch.json")]
    [DataRow("-np -X nosuch t")]
    public async Task Error_WithTheOperatingSystemsText_MatchesGdu(string commandLine) =>
        await AssertMatchesGduAsync(commandLine.Split(' '));

    // Windows alone: elsewhere the table shows the machine's own disks, whose free space changes between the two runs.
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("-d")]
    [DataRow("--show-disks -n --si t")]
    public async Task ShowDisks_OnWindows_IsRefused_MatchesGdu(string commandLine) =>
        await AssertMatchesGduAsync(commandLine.Split(' '));

    [TestMethod]
    [OSCondition(OperatingSystems.Windows | OperatingSystems.Linux)]
    public async Task ConfigFile_Missing_IsIgnoredWithAWarning_MatchesGdu() =>
        await AssertMatchesGduAsync(_ => ["--config-file", "nosuch.yaml", "-npa", "t/c"], withEmptyConfig: false);

    // __complete must be the first word, so no --config-file goes before it: completing reads no config value.
    [TestMethod]
    [DataRow("__complete")]
    [DataRow("__complete", "")]
    [DataRow("__complete", "--t")]
    [DataRow("__complete", "-")]
    [DataRow("__completeNoDesc", "-")]
    [DataRow("__complete", "-n", "")]
    [DataRow("__complete", "--top", "")]
    [DataRow("__complete", "--foo", "")]
    [DataRow("__complete", "--foo=")]
    [DataRow("__complete", "completion", "")]
    [DataRow("__complete", "completion", "bash", "-")]
    [DataRow("__complete", "help", "completion", "b")]
    [DataRow("__complete", "--", "c")]
    public async Task DynamicCompletion_AnswersTheCompletionScripts_MatchesGdu(params string[] arguments) =>
        await AssertMatchesGduAsync(_ => arguments, withEmptyConfig: false);

    private Task AssertMatchesGduAsync(params string[] arguments) => AssertMatchesGduAsync(_ => arguments);

    private async Task AssertMatchesGduAsync(Func<string, string[]> argumentsAt, bool withEmptyConfig = true)
    {
        string? gdu = UpstreamEnvironment.Find("gdu", Environment.GetEnvironmentVariable);
        if (gdu is null)
        {
            Assert.Inconclusive($"gdu is not installed: set {UpstreamEnvironment.VariableName("gdu")} with Set-DifferentialEnvironment.ps1.");
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-gdu-");
        try
        {
            string fixtureRoot = Path.Combine(temporary.FullName, "fixture");
            string[] arguments = argumentsAt(fixtureRoot);
            DifferentialCase differentialCase = new(["disk"], withEmptyConfig ? ["--config-file", EmptyConfigFile, .. arguments] : arguments);
            DifferentialOutcome outcome = await new DifferentialHarness(new ChildProcessRunner(), gdu, SnipExecutablePath)
                .RunAsync(differentialCase, Fixture, fixtureRoot, TestContext.CancellationToken);
            Assert.IsTrue(outcome.IsMatch, $"gdu {string.Join(' ', differentialCase.Arguments)}{Environment.NewLine}{outcome.DifferenceReport}");
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }
}
