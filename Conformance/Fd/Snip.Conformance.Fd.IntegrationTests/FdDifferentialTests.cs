namespace Snip.Conformance.Fd;

/// <summary>
/// Runs <c>snip find</c> and the pinned fd 10.5.2 on the same fixture, one test per option of the first slice
/// (Documentation/Product/Upstreams/Fd.md), and compares exit code, standard output and standard error byte for byte.
/// </summary>
/// <remarks>
/// fd prints results in walk order, which is not stable across threads or file systems, so every case is chosen to
/// print at most one result. fd also prints <c>/</c> on Windows when <c>MSYSTEM</c> is set, so every case removes it.
/// </remarks>
[TestClass]
[TestCategory("Integration")]
public sealed class FdDifferentialTests
{
    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    // The tree Fd.md was measured on. The empty .git directory makes fd treat the root as a git repository,
    // so the .gitignore applies.
    private static readonly FixtureTreeBuilder Fixture = new FixtureTreeBuilder()
        .AddDirectory(".git")
        .AddFile(".gitignore", "ignored/\n")
        .AddFile("src/main.rs", "fn main() {}\n")
        .AddFile("src/sub/lib.rs", "pub fn lib() {}\n")
        .AddFile("docs/readme.md", "# readme\n")
        .AddFile("data.json", "{}\n")
        .AddFile(".env", "KEY=value\n")
        .AddFile(".hidden/secret.rs", "secret\n")
        .AddFile("ignored/skip.rs", "skip\n");

    private static readonly Dictionary<string, string?> Environment = new() { ["MSYSTEM"] = null };

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task NoOption_ListsWhatIsNeitherHiddenNorIgnored_MatchesFd() =>
        await AssertMatchesFdAsync("-d", "1", "-t", "f");

    [TestMethod]
    [DataRow("main")]
    [DataRow("^lib\\.rs$")]
    [DataRow("README")]
    [DataRow("zzz")]
    [DataRow("(")]
    public async Task Pattern_MatchesTheFileName_MatchesFd(string pattern) => await AssertMatchesFdAsync(pattern);

    [TestMethod]
    [DataRow("json")]
    [DataRow(".JSON")]
    public async Task Extension_KeepsFilesWithThatExtension_MatchesFd(string extension) =>
        await AssertMatchesFdAsync("-e", extension);

    [TestMethod]
    [DataRow("d", "sub")]
    [DataRow("directory", "sub")]
    [DataRow("f", "lib")]
    [DataRow("f", "sub")]
    [DataRow("q", "sub")]
    public async Task Type_KeepsEntriesOfThatType_MatchesFd(string type, string pattern) =>
        await AssertMatchesFdAsync("-t", type, pattern);

    [TestMethod]
    [DataRow("secret", true)]
    [DataRow("secret", false)]
    [DataRow("^\\.env$", true)]
    public async Task Hidden_AddsHiddenEntries_MatchesFd(string pattern, bool hidden) =>
        await AssertMatchesFdAsync(hidden ? ["-H", pattern] : [pattern]);

    [TestMethod]
    [DataRow("skip", true)]
    [DataRow("skip", false)]
    public async Task NoIgnore_AddsIgnoredEntries_MatchesFd(string pattern, bool noIgnore) =>
        await AssertMatchesFdAsync(noIgnore ? ["-I", pattern] : [pattern]);

    [TestMethod]
    [DataRow("1", "data")]
    [DataRow("2", "lib")]
    [DataRow("3", "lib")]
    [DataRow("x", "lib")]
    public async Task MaxDepth_LimitsTheDescent_MatchesFd(string depth, string pattern) =>
        await AssertMatchesFdAsync("-d", depth, pattern);

    [TestMethod]
    public async Task AbsolutePath_PrintsTheFullPath_MatchesFd() => await AssertMatchesFdAsync("-a", "main");

    [TestMethod]
    public async Task Print0_EndsEachResultInNul_MatchesFd() => await AssertMatchesFdAsync("-0", "-e", "md");

    [TestMethod]
    [DataRow("*.json")]
    [DataRow("main")]
    [DataRow("lib.rs")]
    public async Task Glob_MatchesTheWholeFileName_MatchesFd(string glob) => await AssertMatchesFdAsync("-g", glob);

    [TestMethod]
    [DataRow("hash-object")]
    [DataRow("no-such-git-command")]
    public async Task Exec_RunsTheCommandPerResult_MatchesFd(string gitCommand) =>
        await AssertMatchesFdAsync("-e", "json", "-x", "git", gitCommand);

    [TestMethod]
    [DataRow("-L", "--show-errors", "--one-file-system", "main")]
    [DataRow("--follow", "--no-follow", "main")]
    [DataRow("--follow=x")]
    [DataRow("--no-follow=x")]
    public async Task FollowAndShowErrorsAndOneFileSystem_OnATreeWithoutLinks_MatchFd(params string[] arguments) =>
        await AssertMatchesFdAsync(arguments);

    [TestMethod]
    [DataRow(".")]
    [DataRow("./")]
    public async Task CurrentDirectoryAsTheSearchPath_KeepsTheDotPrefix_MatchesFd(string path) =>
        await AssertMatchesFdAsync("main", path);

    [TestMethod]
    public async Task UnknownOption_IsAUsageError_MatchesFd() => await AssertMatchesFdAsync("--nope");

    [TestMethod]
    public async Task MissingSearchPath_IsAnError_MatchesFd() => await AssertMatchesFdAsync("main", "nosuchdir");

    private async Task AssertMatchesFdAsync(params string[] arguments)
    {
        string? fd = UpstreamEnvironment.Find("fd", System.Environment.GetEnvironmentVariable);
        if (fd is null)
        {
            Assert.Inconclusive($"fd is not installed: set {UpstreamEnvironment.VariableName("fd")} with Set-DifferentialEnvironment.ps1.");
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-fd-");
        try
        {
            DifferentialCase differentialCase = new(["find"], arguments) { Environment = Environment };
            DifferentialOutcome outcome = await new DifferentialHarness(new ChildProcessRunner(), fd, SnipExecutablePath)
                .RunAsync(differentialCase, Fixture, Path.Combine(temporary.FullName, "fixture"), TestContext.CancellationToken);
            Assert.IsTrue(outcome.IsMatch, $"fd {string.Join(' ', arguments)}{System.Environment.NewLine}{outcome.DifferenceReport}");
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }
}
