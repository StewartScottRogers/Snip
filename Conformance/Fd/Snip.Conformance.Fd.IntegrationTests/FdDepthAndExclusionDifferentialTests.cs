using System.Text;

namespace Snip.Conformance.Fd;

/// <summary>
/// Runs <c>snip find</c> and the pinned fd 10.5.2 on one tree with <c>--min-depth</c>, <c>--exact-depth</c>, <c>--prune</c>,
/// <c>-E</c>, <c>--ignore-file</c> and <c>--ignore-contain</c>, and compares exit code, standard error and the lines of standard output.
/// </summary>
/// <remarks>The lines are sorted first, because fd's walk order is not stable.</remarks>
[TestClass]
[TestCategory("Integration")]
public sealed class FdDepthAndExclusionDifferentialTests
{
    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task Depth_MatchesFd() => await AssertMatchFdAsync(
    [
        ["--min-depth", "3"], ["--mindepth=3"], ["--min-depth", "0"], ["--min-depth", "+2", ".", "a"], ["--exact-depth", "2"], ["--exact-depth", "0"],
        ["--exact-depth", "1", ".", "a", "m"], ["--min-depth", "2", "-d", "3"], ["--min-depth", "3", "--max-depth", "1"],
        ["--min-depth", "2", "--min-depth", "4"], ["--exact-depth", "2", "--exact-depth", "3"], ["--min-depth", "18446744073709551615"],
    ]);

    [TestMethod]
    public async Task Prune_MatchesFd() => await AssertMatchFdAsync(
    [
        ["--prune", "a"], ["--prune", "^a$"], ["--prune", "--prune", "a"], ["--prune", "--min-depth", "2", "b"], ["--prune", "-t", "f", "a"],
        ["--prune", "-t", "d"], ["--prune", "-e", "txt"], ["--prune", ".", "a"], ["--prune", "--format", "{}", "a"], ["--prune", "-d", "2", "a"],
    ]);

    [TestMethod]
    public async Task Exclude_MatchesFd() => await AssertMatchFdAsync(
    [
        ["-E", "a"], ["-Ea"], ["-E=a"], ["--exclude=a/b"], ["-E", "*.txt"], ["-E", "/a"], ["-E", "a/"], ["-E", "top.txt/"], ["-E", "b", "-E", "two*"],
        ["-E", "!bang"], ["-E", "!top.txt"], ["-E", "#hash"], ["-E", ""], ["-E", " "], ["-E", "!"], ["-E", "-"], ["-E", "/"], ["-E", "/ "], ["-E", "a//"],
        ["-E", "a\\/"], ["-E", "top.txt "], ["-E", "./a"], ["-E", "A"], ["-i", "-E", "A"], ["-E", "**"], ["-E", "a/**"], ["-E", "**/b"], ["-E", "a/*"],
        ["-E", "[!a]*"], ["-E", "{a,other}"], ["-E", "a\\b"], ["-I", "-E", "a"], ["-u", "-E", "a"], ["-H", "-E", ".hid"],
        ["-E", "/b", ".", "a", "other/a"], ["-E", "/o.txt", ".", "a", "other/a/b"], ["-E", "/a/b", ".", ".", "other"], ["-E", "/b", ".", ".", "a"],
        ["-E", "/b", ".", "./a"], ["-E", "/b", ".", "a/"], ["-E", "/keep", ".", "a/../a"], ["-E", "/a/b", "-a", ".", "."], ["-E", "/b", "-a", ".", "a"],
        ["-E", "/marked", ".", ".", "m"], ["-E", "marked", ".", "m"], ["-E", "marked/", "-t", "d"], ["--prune", "-E", "a", "b"],
    ]);

    [TestMethod]
    public async Task ExcludeThatDoesNotParse_MatchesFd() => await AssertMatchFdAsync(
    [
        ["-E", "{"], ["-E", "["], ["-E", "[ "], ["-E", "a{b}{"], ["-E", "{a,"], ["-E", "a}"], ["-E", "[z-a]"], ["-E", "ok", "-E", "["],
        ["-E", "{", "{"], ["-E", "{", "nodir-x", ".", "nodir"], ["--ignore-file", "nope", "-E", "{"],
    ]);

    [TestMethod]
    public async Task IgnoreFile_MatchesFd() => await AssertMatchFdAsync(
    [
        ["--ignore-file", "ig/one"], ["--ignore-file=ig/one", "--ignore-file", "ig/keep"], ["--ignore-file", "ig/keep", "--ignore-file", "ig/one"],
        ["--ignore-file", "ig/one", "--ignore-file", "ig/one"], ["--ignore-file", "ig/one", "-I"], ["--ignore-file", "ig/one", "-u"],
        ["--ignore-file", "ig/anchored"], ["--ignore-file", "ig/anchored", ".", "a"], ["--ignore-file", "ig/anchored", "a"],
        ["--ignore-file", "ig/bad"], ["--ignore-file", "ig/hidden"], ["--ignore-file", "./ig/one", ".", "a", "other"],
        ["--ignore-file", "ig/one", "-E", "a"], ["--ignore-file", "ig/whitelist-log"],
    ]);

    [TestMethod]
    public async Task IgnoreFileThatCannotBeRead_MatchesFd() => await AssertMatchFdAsync(
    [
        ["--ignore-file", "nope"], ["--ignore-file", "ig"], ["--ignore-file", "nope", "--ignore-file", "ig", "--ignore-file", "ig/one"],
        ["--ignore-file", "nope", "--ignore-file", "nope", ".", "a", "other"], ["--ignore-file", "nope", "-I"], ["--ignore-file", "nope", ".", "nodir"],
        ["--ignore-file", "nope", "{"],
    ]);

    [TestMethod]
    public async Task IgnoreContain_MatchesFd() => await AssertMatchFdAsync(
    [
        ["--ignore-contain", "CACHEDIR.TAG"], ["--ignore-contain=nothing", "--ignore-contain", "CACHEDIR.TAG"],
        ["--ignore-contain", "CACHEDIR.TAG", ".", "m/marked"], ["--ignore-contain", "CACHEDIR.TAG", ".", "m/marked/inner"],
        ["--ignore-contain", "inner/x.txt"], ["--ignore-contain", "plain.txt", ".", "m"], ["--ignore-contain", "", "m"], ["--ignore-contain", ".", "m"],
        ["--ignore-contain", "CACHEDIR.TAG", "--min-depth", "3"], ["--ignore-contain", "CACHEDIR.TAG", "-a", ".", "m"],
        ["--prune", "--ignore-contain", "CACHEDIR.TAG", "m"],
    ]);

    [TestMethod]
    public async Task CommandLineFdRefuses_MatchesFd() => await AssertMatchFdAsync(
    [
        ["--min-depth", "x"], ["--min-depth", "-1"], ["--min-depth", ""], ["--min-depth"], ["--exact-depth", "x"], ["--exact-depth"],
        ["--min-depth", "99999999999999999999"], ["--min-depth", "2", "--exact-depth", "3"], ["--exact-depth", "3", "-d", "2"],
        ["-d", "2", "--exact-depth", "3"], ["--exact-depth", "1", "-d", "2", "--mindepth", "3"], ["--prune", "--size", "+1b", "a"],
        ["--size", "+1b", "--prune", "a"], ["--exact-depth", "1", "--prune", "a"], ["--prune", "--exact-depth", "1", "a"],
        ["--exact-depth", "2", "--min-depth", "1", "--prune"], ["--prune", "--size", "+1b", "--size", "+2b", "--exact-depth", "1"],
        ["--size", "+1b", "--exact-depth", "1", "--prune"], ["-E", "a", "--ignore-file", "x", "--ignore-contain", "y", "--min-depth", "1", "--exact-depth", "1"],
        ["--prune=1"], ["-E"], ["--exclude"], ["-E", "-x"], ["--ignore-file"], ["--ignore-file", ""], ["--ignore-file="], ["--ignore-file", "-x"],
        ["--ignore-contain"], ["--ignore-contain", "-x"], ["--exclud", "a"], ["--ignorefile", "a"], ["--min-dept", "1"],
    ]);

    private static FixtureTreeBuilder CreateFixture()
    {
        FixtureTreeBuilder fixture = new FixtureTreeBuilder()
            .AddFile("ig/one", "*.txt\n")
            .AddFile("ig/keep", "!*.txt\n")
            .AddFile("ig/anchored", "/a/b\n")
            .AddFile("ig/bad", "a{\n[z-a]\ntop.txt\n")
            .AddFile("ig/hidden", "!.hid\n")
            .AddFile("ig/whitelist-log", "!*.log\n")
            .AddFile(".gitignore", "*.log\n")
            .AddFile(".ignore", "ignored-by-dot\n");
        string[] files =
        [
            "top.txt", "a/one.txt", "a/b/two.txt", "a/b/c/three.txt", "a/keep/k.log", "a/keep/kept", "other/a/b/o.txt",
            "m/marked/CACHEDIR.TAG", "m/marked/inner/x.txt", "m/plain.txt", ".hid", "!bang", "#hash", "UP.TXT", "ignored-by-dot",
        ];
        foreach (string file in files)
        {
            fixture.AddFile(file, "x");
        }

        return fixture;
    }

    private static string[] SortedLines(ProcessResult result) =>
        [.. Encoding.UTF8.GetString(result.StandardOutput.Span).Split('\n').Order(StringComparer.Ordinal)];

    private async Task AssertMatchFdAsync(string[][] commandLines)
    {
        string? fd = UpstreamEnvironment.Find("fd", System.Environment.GetEnvironmentVariable);
        if (fd is null)
        {
            Assert.Inconclusive($"fd is not installed: set {UpstreamEnvironment.VariableName("fd")} with Set-DifferentialEnvironment.ps1.");
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-fd-exclusions-");
        try
        {
            string home = Path.Combine(temporary.FullName, "home");

            // fd's own global ignore file, which every --ignore-file must override.
            foreach (string configuration in new[] { Path.Combine(home, ".config", "fd"), Path.Combine(temporary.FullName, "roaming", "fd") })
            {
                Directory.CreateDirectory(configuration);
                await File.WriteAllTextAsync(Path.Combine(configuration, "ignore"), "kept\n", TestContext.CancellationToken);
            }

            Dictionary<string, string?> environment = new()
            {
                ["MSYSTEM"] = null,
                ["GIT_DIR"] = null,
                ["HOME"] = home,
                ["USERPROFILE"] = home,
                ["APPDATA"] = Path.Combine(temporary.FullName, "roaming"),
                ["XDG_CONFIG_HOME"] = null,
                ["GIT_CONFIG_GLOBAL"] = null,
                ["GIT_CONFIG_SYSTEM"] = Path.Combine(temporary.FullName, "no-system-configuration"),
            };
            DifferentialHarness harness = new(new ChildProcessRunner(), fd, SnipExecutablePath);
            foreach (string[] commandLine in commandLines)
            {
                DifferentialOutcome outcome = await harness.RunAsync(
                    new(["find"], commandLine) { Environment = environment }, CreateFixture(), Path.Combine(temporary.FullName, "fixture"), TestContext.CancellationToken);

                string situation = "fd " + string.Join(' ', commandLine.Select(argument => $"'{argument}'"));
                Assert.AreEqual(outcome.Upstream.ExitCode, outcome.Snip.ExitCode, situation);
                Assert.AreEqual(Encoding.UTF8.GetString(outcome.Upstream.StandardError.Span), Encoding.UTF8.GetString(outcome.Snip.StandardError.Span), situation);
                CollectionAssert.AreEqual(SortedLines(outcome.Upstream), SortedLines(outcome.Snip), $"{situation}{System.Environment.NewLine}{outcome.DifferenceReport}");
            }
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }
}
