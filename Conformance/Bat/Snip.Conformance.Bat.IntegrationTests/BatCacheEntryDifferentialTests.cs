namespace Snip.Conformance.Bat;

/// <summary>
/// Runs <c>snip view</c> and the pinned bat 0.27.0 in a working directory that has a file or a folder named <c>cache</c>, where bat has no
/// <c>cache</c> subcommand, and compares exit code, standard output and standard error. Each run has config and cache directories of its own.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class BatCacheEntryDifferentialTests
{
    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow(false, "cache")]
    [DataRow(false, "cache --clear")]
    [DataRow(false, "cache --build")]
    [DataRow(false, "cache -n")]
    [DataRow(false, "cache cache")]
    [DataRow(false, "cache a.txt")]
    [DataRow(true, "cache")]
    [DataRow(true, "cache --clear")]
    [DataRow(true, "cache --build")]
    [DataRow(true, "cache -n")]
    [DataRow(true, "cache cache")]
    [DataRow(true, "cache a.txt")]
    [DataRow(false, "--paging=never --help")]
    [DataRow(true, "--paging=never --help")]
    public async Task CacheWithAnEntryNamedCache_MatchesBat(bool folder, string commandLine)
    {
        string? bat = UpstreamEnvironment.Find("bat", Environment.GetEnvironmentVariable);
        if (bat is null)
        {
            Assert.Inconclusive($"bat is not installed: set {UpstreamEnvironment.VariableName("bat")} with Set-DifferentialEnvironment.ps1.");
        }

        FixtureTreeBuilder builder = new FixtureTreeBuilder()
            .AddFile("empty.conf", string.Empty)
            .AddFile("a.txt", "a\n")
            .AddFile(folder ? "cache/inside.txt" : "cache", "I am cache\n");
        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-bat-cache-entry-");
        try
        {
            using FixtureTree tree = builder.WriteTo(Path.Combine(temporary.FullName, "fixture"));
            ProcessResult expected = await RunAsync(bat, commandLine.Split(' '), tree.RootPath);
            ProcessResult actual = await RunAsync(SnipExecutablePath, ["view", .. commandLine.Split(' ')], tree.RootPath);

            string differences = ProcessResultComparer.DescribeDifferences(expected, actual);
            Assert.AreEqual(string.Empty, differences, $"bat {commandLine}: {differences}");
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }

    private async Task<ProcessResult> RunAsync(string program, string[] arguments, string workingDirectory)
    {
        ProcessCommand command = new(program, arguments, workingDirectory)
        {
            Environment = new Dictionary<string, string?>
            {
                ["BAT_CONFIG_PATH"] = "empty.conf",
                ["BAT_CONFIG_DIR"] = "config",
                ["BAT_CACHE_PATH"] = "kept",
                ["BAT_OPTS"] = null,
                ["BAT_PAGER"] = null,
                ["BAT_PAGING"] = null,
                ["BAT_STYLE"] = null,
                ["BAT_THEME"] = null,
                ["NO_COLOR"] = null,
                ["PAGER"] = null,
            },
        };
        return await new ChildProcessRunner().RunAsync(command, TestContext.CancellationToken);
    }
}
