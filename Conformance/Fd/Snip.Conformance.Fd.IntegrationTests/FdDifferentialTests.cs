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

    // Names a program could take for an option.
    private static readonly FixtureTreeBuilder DashFixture = new FixtureTreeBuilder()
        .AddFile("-dash.toml", "dash = 1\n")
        .AddFile("-/single.log", "single\n")
        .AddFile("-d/deep.ini", "deep\n");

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

    // fd accepts 250 parts in one another and refuses 251.
    [TestMethod]
    [DataRow("(", "main", ")", 249)]
    [DataRow("(", "\\w", ")", 251)]
    [DataRow("(?:", "m", ")", 250)]
    [DataRow("(?:", "m", ")", 251)]
    [DataRow("[", "j", "]", 250)]
    [DataRow("[", "j", "]", 251)]
    [DataRow("([", "j", "])", 125)]
    [DataRow("([", "j", "])", 126)]
    [DataRow("(a|", "json", ")", 124)]
    [DataRow("(a|", "json", ")", 125)]
    [DataRow("", "json", "*", 249)]
    [DataRow("", "json", "*", 251)]
    [DataRow("(", "a\nb", ")", 300)]
    [DataRow("[", "a\n", "]", 300)]
    [DataRow("(", "\n[z-a]\r\n", ")", 300)]
    [DataRow("[", "z-a", "]", 300)]
    [DataRow("(", "\U0001F600", ")", 300)]
    public async Task PatternNestedAroundTheLimit_IsAcceptedOrRefused_MatchesFd(string open, string middle, string close, int times) =>
        await AssertMatchesFdAsync(string.Concat(Enumerable.Repeat(open, times)) + middle + string.Concat(Enumerable.Repeat(close, times)), "data.json");

    // An error of syntax comes before that of depth.
    [TestMethod]
    [DataRow("(", 300, 299, "")]
    [DataRow("(", 300, 301, "")]
    [DataRow("[", 300, 299, "")]
    [DataRow("[", 300, 300, "(")]
    [DataRow("[", 300, 300, ")")]
    [DataRow("(", 300, 300, "\n(?z)")]
    public async Task PatternTooDeepAndNotValid_IsRefusedForItsSyntax_MatchesFd(string open, int opened, int closed, string after) =>
        await AssertMatchesFdAsync(string.Concat(Enumerable.Repeat(open, opened)) + "a" + new string(open == "(" ? ')' : ']', closed) + after);

    [TestMethod]
    [DataRow("\U0001F600(")]
    [DataRow("\U0001F600\n\U0001F600[z-a]")]
    [DataRow("(?P<n>a)\n(?P<n>b)")]
    [DataRow("a{2\n")]
    [DataRow("1\n2\n3\n4\n5\n6\n7\n8\n(\n")]
    public async Task InvalidPatternOfSeveralLinesOrWideCharacters_ShowsWhereItIsWrong_MatchesFd(string pattern) => await AssertMatchesFdAsync(pattern);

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
    [DataRow("toml")]
    [DataRow("-d1", "^-d$")]
    [DataRow("deep")]
    [DataRow("-0", "toml")]
    [DataRow("-a", "toml")]
    [DataRow("-c", "always", "toml")]
    [DataRow("single", "-")]
    [DataRow("-0", "single", "-")]
    [DataRow("-a", "single", "-")]
    [DataRow("single", "./-")]
    [DataRow("deep", "--", "-d")]
    [DataRow("toml", "-x", "git", "hash-object")]
    [DataRow("toml", "-X", "git", "hash-object")]
    [DataRow("toml", "-x", "git", "hash-object", "{/}")]
    [DataRow("toml", "-X", "git", "hash-object", "{/}")]
    [DataRow("single", "-", "-x", "git", "hash-object")]
    public async Task NameOrSearchPathStartingWithADash_MatchesFd(params string[] arguments) =>
        await AssertMatchesFdAsync(DashFixture, [], arguments);

    [TestMethod]
    [DataRow("zzz", "")]
    [DataRow("zzz", "src", "")]
    [DataRow("zzz", "", "-t")]
    [DataRow("zzz", "", "--nope")]
    public async Task EmptySearchPath_IsAUsageError_MatchesFd(params string[] arguments) => await AssertMatchesFdAsync(arguments);

    [TestMethod]
    public async Task UnknownOption_IsAUsageError_MatchesFd() => await AssertMatchesFdAsync("--nope");

    [TestMethod]
    public async Task MissingSearchPath_IsAnError_MatchesFd() => await AssertMatchesFdAsync("main", "nosuchdir");

    [TestMethod]
    [DataRow("home/.gitconfig", "[core]\n\texcludesFile = ~/excluded\n")]
    [DataRow("home/.gitconfig", "[include]\n\tpath = excluded\n")]
    [DataRow("home/.config/git/ignore", "data.json\n")]
    [DataRow("home/.config/fd/ignore", "data.json\n")]
    [DataRow("roaming/fd/ignore", "data.json\n")]
    [DataRow("home/.config/fd/ignore", "a{\ndata.json\n")]
    [DataRow("roaming/fd/ignore", "a{\ndata.json\n")]
    [DataRow("roaming/fd/ignore", "a{\n}b\ndata.json\n")]
    public async Task GlobalIgnoreFile_OfTheUser_MatchesFd(string file, string content)
    {
        Dictionary<string, string> userFiles = new() { ["home/excluded"] = "data.json\n", [file] = content };

        await AssertMatchesFdAsync(userFiles, "data");
        await AssertMatchesFdAsync(userFiles, "-I", "data");
    }

    private Task AssertMatchesFdAsync(params string[] arguments) => AssertMatchesFdAsync(Fixture, [], arguments);

    private Task AssertMatchesFdAsync(Dictionary<string, string> userFiles, params string[] arguments) =>
        AssertMatchesFdAsync(Fixture, userFiles, arguments);

    /// <summary>Compares one command line on <paramref name="fixture"/>, run by a user whose home and configuration directories hold only <paramref name="userFiles"/>.</summary>
    private async Task AssertMatchesFdAsync(FixtureTreeBuilder fixture, Dictionary<string, string> userFiles, string[] arguments)
    {
        string? fd = UpstreamEnvironment.Find("fd", System.Environment.GetEnvironmentVariable);
        if (fd is null)
        {
            Assert.Inconclusive($"fd is not installed: set {UpstreamEnvironment.VariableName("fd")} with Set-DifferentialEnvironment.ps1.");
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-fd-");
        try
        {
            foreach ((string path, string content) in userFiles)
            {
                FileInfo file = new(Path.Combine(temporary.FullName, path));
                file.Directory!.Create();
                await File.WriteAllTextAsync(file.FullName, content, TestContext.CancellationToken);
            }

            DifferentialCase differentialCase = new(["find"], arguments) { Environment = EnvironmentOfUserIn(temporary.FullName) };
            DifferentialOutcome outcome = await new DifferentialHarness(new ChildProcessRunner(), fd, SnipExecutablePath)
                .RunAsync(differentialCase, fixture, Path.Combine(temporary.FullName, "fixture"), TestContext.CancellationToken);
            Assert.IsTrue(outcome.IsMatch, $"fd {string.Join(' ', arguments)}{System.Environment.NewLine}{outcome.DifferenceReport}");
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }

    // Neither program may read the configuration of the user who runs the tests.
    private static Dictionary<string, string?> EnvironmentOfUserIn(string directory) => new()
    {
        ["MSYSTEM"] = null,
        ["HOME"] = Path.Combine(directory, "home"),
        ["USERPROFILE"] = Path.Combine(directory, "home"),
        ["APPDATA"] = Path.Combine(directory, "roaming"),
        ["XDG_CONFIG_HOME"] = null,
        ["GIT_CONFIG_GLOBAL"] = null,
        ["GIT_CONFIG_SYSTEM"] = Path.Combine(directory, "no-system-configuration"),
    };
}
