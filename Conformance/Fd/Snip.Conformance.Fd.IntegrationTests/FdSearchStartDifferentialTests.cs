using System.Text;

namespace Snip.Conformance.Fd;

/// <summary>
/// Runs <c>snip find</c> and the pinned fd 10.5.2 on one tree with <c>-C</c>, <c>--search-path</c> and <c>--relative-path</c>, and
/// compares exit code, standard error and the lines of standard output.
/// </summary>
/// <remarks>
/// The lines are sorted first, because fd's walk order is not stable; commands run with <c>-j1</c>, and <c>-X</c> with one match,
/// for it takes its arguments in that order.
/// </remarks>
[TestClass]
[TestCategory("Integration")]
public sealed class FdSearchStartDifferentialTests
{
    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task BaseDirectory_MatchesFd() => await AssertMatchFdAsync(
    [
        [".", "-C", "base"], [".", "--base-directory", "base"], [".", "--base-directory=base"], [".", "-Cbase"], [".", "-C=base"],
        [".", "-C", "base", "-C", "other"], [".", "-C", "base", "../other"], [".", "-C", "base", "sub"], [".", "-C", "base", "-a"],
        [".", "-C", "base", "-a", "sub"], ["-p", "base.sub", "-C", "base"], [".", "-C", "base", "-0"], [".", "-C", "base", "--strip-cwd-prefix"],
        [".", "-C", "base", "--strip-cwd-prefix=never"], [".", "-C", "base/sub/..", "-a"], [".", "-C", "base", "--ignore-file", "../ignored"],
        [".", "-C", "base", "--ignore-file", "nofile"], [".", "-C", "base", "--ignore-contain", "b.log"], [".", "-C", "base", "-E", "sub"],
    ]);

    [TestMethod]
    public async Task SearchPathAndRelativePath_MatchFd() => await AssertMatchFdAsync(
    [
        ["--search-path", "base"], ["--search-path=base"], [".", "--search-path", "base", "--search-path", "other"], ["txt", "--search-path", "base"],
        ["--search-path", "base", "txt"], ["--search-path", "."], ["--search-path", "missing"], [".", "--search-path", "missing", "--search-path", "other"],
        [".", "-C", "base", "--search-path", "sub"], [".", "-C", "base", "--search-path", "../other"], [".", "-a", "--relative-path"],
        [".", "--relative-path", "-a"], [".", "-a", "--relative-path", "-a"], [".", "--relative-path"],
        [".", "-a", "--relative-path", "--search-path", "base"],
    ]);

    [TestMethod]
    public async Task CommandStartsInTheBaseDirectory_MatchesFd() => await AssertMatchFdAsync(OperatingSystem.IsWindows()
        ?
        [
            ["txt", "-C", "base", "-j1", "-x", "./tool.bat"], ["^a[.]txt$", "-C", "base", "-X", "./tool.bat"], ["txt", "-C", "base", "-j1", "-x", "sub/inner.bat"],
            ["txt", "-C", "base", "-j1", "-x", "tool.bat"], ["txt", "-C", "base", "-a", "-j1", "-x", "./tool.bat"],
            ["txt", "-C", "base", "-j1", "-x", "cmd", "/c", "tool.bat"], ["txt", "--search-path", "base", "-j1", "-x", "cmd", "/c", "echo"],
        ]
        :
        [
            ["txt", "-C", "base", "-j1", "-x", "sh", "tool.sh"], ["^a[.]txt$", "-C", "base", "-X", "sh", "tool.sh"],
            ["txt", "-C", "base", "-a", "-j1", "-x", "sh", "tool.sh"], ["txt", "-C", "base", "-j1", "-x", "tool.sh"],
            ["txt", "-C", "base", "-j1", "-x", "./missing"], ["txt", "--search-path", "base", "-j1", "-x", "echo"],
        ]);

    [TestMethod]
    public async Task BaseDirectoryThatIsNone_MatchesFd() => await AssertMatchFdAsync(
    [
        [".", "-C", "missing"], [".", "-C", "one.txt"], [".", "-C", "missing", "nothere"], ["-C", "missing", "--path-separator", "ab"],
        ["-C", "missing", "--changed-within", "zz"], ["-C", "missing", "("], ["-C", "missing", "--search-path", "nothere"],
        ["-C", "missing", "-X", "{}"], ["-C", "missing", "-X", "echo", "{}", "{}"],
    ]);

    [TestMethod]
    public async Task CommandLineFdRefuses_MatchesFd() => await AssertMatchFdAsync(
    [
        [".", "-C", ""], [".", "-C"], ["--base-directory="], ["--base-directory", "--hidden"], ["--search-path", ""], ["--search-path="],
        ["--search-path"], ["--search-path", "-x"], ["--search-path", "", "extra"], ["--search-path", "", "--search-path", "base"],
        ["--search-path", "", "--nope"], ["-C", "", "--nope"], [".", "other", "--search-path", "base"], [".", "--search-path", "base", "other"],
        ["--search-path", "base", ".", "other"], ["--search-path", "base", "--strip-cwd-prefix"], ["--strip-cwd-prefix", "--search-path", "base"],
        [".", "other", "--strip-cwd-prefix", "--search-path", "base"], ["--search-path", "base", "-x", "echo", ";", "--strip-cwd-prefix"],
        ["--search-path", "base", "--nope"], ["--search-path", "base", "--print0x"], ["--search-path", "base", "-a", "--nope"],
        ["--search-path", "base", "--relative-path", "--nope"], ["--search-path", "base", "--base-directory", ".", "--nope"],
        [".", "other", "--base-directory", "base", "--nope"], ["--relative-path=x"], ["--search-path", "base", "--batch-size", "2"],
        ["--search-path", "base", "-g", "--exact"],
    ]);

    private static FixtureTreeBuilder CreateFixture()
    {
        FixtureTreeBuilder fixture = new();
        foreach (string file in new[] { "one.txt", "base/a.txt", "base/sub/b.log", "base/sub/deep/c.txt", "other/four.txt" })
        {
            fixture.AddFile(file, "x");
        }

        return fixture
            .AddFile("ignored", "sub/\n")
            .AddFile("base/tool.bat", "@echo %CD% %*\r\n")
            .AddFile("base/sub/inner.bat", "@echo inner %CD% %*\r\n")
            .AddFile("base/tool.sh", "pwd; echo \"$@\"\n");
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

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-fd-start-");
        try
        {
            string home = Path.Combine(temporary.FullName, "home");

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
