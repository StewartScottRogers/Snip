using System.Text;

namespace Snip.Conformance.Fd;

/// <summary>
/// Runs <c>snip find</c> and the pinned fd 10.5.2 on one tree with <c>-l</c> and <c>--hyperlink</c>, and compares exit code, standard
/// error and the lines of standard output.
/// </summary>
/// <remarks>
/// The lines are sorted first, because fd's walk order is not stable. The fixture's times are fixed, so <c>ls</c> writes the same lines
/// for both. The listing tests need an <c>ls</c> on <c>PATH</c>; on Windows that is GNU's, such as the one Git installs.
/// </remarks>
[TestClass]
[TestCategory("Integration")]
public sealed class FdListDetailsAndHyperlinkDifferentialTests
{
    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task ListDetails_MatchesFd()
    {
        RequireLs();

        await AssertMatchFdAsync(
        [
            ["-l"], ["--list-details"], ["-l", "-l"], ["-l", "txt"], ["-l", "nothing-matches"], ["-l", ".", "sub"], ["-l", ".", "./sub", "sub"],
            ["-l", "--color=always"], ["-l", "--color", "never"], ["-l", "--batch-size", "1"], ["-l", "--batch-size=2", "txt"],
            ["-l", "--strip-cwd-prefix"], ["-l", "--strip-cwd-prefix=never"], ["-l", "-C", "sub"], ["-l", "--search-path", "sub"],
            ["-l", "--hyperlink=always"], ["-l", "--path-separator", "/"], ["-l", "-t", "d"], ["-l", "-H"], ["-al"],
        ]);
    }

    [TestMethod]
    public async Task ListDetailsWithoutLsOnPath_MatchesFd() => await AssertMatchFdAsync(
    [
        ["-l"], ["--list-details", "nothing-matches"], ["-l", "("], ["-l", "--changed-within", "zz"], ["-l", "--path-separator", "abc"],
        ["-l", ".", "missing"], ["-l", "a/b"],
    ], emptyPath: true);

    [TestMethod]
    public async Task ListDetailsBesideAnOptionFdRefusesItWith_MatchesFd() => await AssertMatchFdAsync(
    [
        ["-l", "-a"], ["-a", "-l"], ["-l", "-0"], ["-0", "-l"], ["-l", "--format", "x"], ["--format", "x", "-l"], ["-l", "-x", "echo"],
        ["-x", "echo", ";", "-l"], ["-l", "-X", "echo"], ["-X", "echo", ";", "-l"], ["-l", "-q"], ["-q", "-l"], ["-l", "--has-results"],
        ["-l", "--max-results", "1"], ["--max-results=1", "-l"], ["-l", "-1"], ["-1", "-l"], ["-l", "-a", "-q", "-0"],
        ["-l", "-a", "--batch-size", "1"], ["-l", "--relative-path", "-a"], ["-a", "--relative-path", "-l", "--nope"], ["--list-details=1"],
        ["-l", "--nope"], ["--list-detail"],
    ]);

    [TestMethod]
    public async Task Hyperlink_MatchesFd() => await AssertMatchFdAsync(
    [
        ["--hyperlink"], ["--hyper"], ["--hyperlink=auto"], ["--hyperlink=never"], ["--hyperlink=always"], ["--hyper=always"],
        ["--hyperlink", "--color=always"], ["--hyper=auto", "--color=always"], ["--color=always", "--hyperlink=never"],
        ["--hyperlink=always", "--color=always"], ["--hyperlink=always", "--hyperlink=never"], ["--hyperlink=never", "--hyperlink=always"],
        ["--hyperlink=always", "-0"], ["--hyperlink=always", "--format", "<{}>"], ["--hyperlink", "--color=always", "--format", "{/}"],
        ["--hyperlink=always", "-a"], ["--hyperlink=always", ".", "sub", "./sub"], ["--hyperlink=always", ".", "../fixture/sub"],
        ["--hyperlink=always", "-C", "sub"], ["--hyperlink=always", "-C", "sub/..", "--strip-cwd-prefix=never"],
        ["--hyperlink=always", "--path-separator", ":"], ["--hyperlink=always", "-q"], ["--hyperlink=always", "-j1", "-x", "echo"],
        ["--hyperlink", "never"],
    ]);

    [TestMethod]
    public async Task HyperlinkValueFdRefuses_MatchesFd() => await AssertMatchFdAsync(
    [
        ["--hyperlink="], ["--hyperlink=bogus"], ["--hyper=alway"], ["--hyperlink=Always"], ["--hyperlinks"], ["--hyperlink", "--nope"],
    ]);

    private static void RequireLs()
    {
        string name = OperatingSystem.IsWindows() ? "ls.exe" : "ls";
        string[] directories = (System.Environment.GetEnvironmentVariable("PATH") ?? string.Empty).Split(Path.PathSeparator);
        if (!Array.Exists(directories, directory => File.Exists(Path.Combine(directory, name))))
        {
            Assert.Inconclusive("No ls is on PATH.");
        }
    }

    private static FixtureTreeBuilder CreateFixture()
    {
        FixtureTreeBuilder fixture = new();
        foreach (string file in new[] { "one.txt", "sp ace#%é.md", "semi;colon=&+@.txt", "sub/b.log", "sub/deep/c.txt", ".hidden" })
        {
            fixture.AddFile(file, "x");
        }

        // Windows refuses a control character in a name.
        if (!OperatingSystem.IsWindows())
        {
            fixture.AddFile("esc\u001b]8;;\u0007.txt", "x").AddFile("line\nbreak.txt", "x");
        }

        return fixture;
    }

    private static string[] SortedLines(ProcessResult result) =>
        [.. Encoding.UTF8.GetString(result.StandardOutput.Span).Split('\n').Order(StringComparer.Ordinal)];

    private async Task AssertMatchFdAsync(string[][] commandLines, bool emptyPath = false)
    {
        string? fd = UpstreamEnvironment.Find("fd", System.Environment.GetEnvironmentVariable);
        if (fd is null)
        {
            Assert.Inconclusive($"fd is not installed: set {UpstreamEnvironment.VariableName("fd")} with Set-DifferentialEnvironment.ps1.");
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-fd-list-");
        try
        {
            string home = Path.Combine(temporary.FullName, "home");

            Dictionary<string, string?> environment = new()
            {
                ["MSYSTEM"] = null,
                ["GIT_DIR"] = null,
                ["LS_COLORS"] = null,
                ["NO_COLOR"] = null,
                ["HOME"] = home,
                ["USERPROFILE"] = home,
                ["APPDATA"] = Path.Combine(temporary.FullName, "roaming"),
                ["XDG_CONFIG_HOME"] = null,
                ["GIT_CONFIG_GLOBAL"] = null,
                ["GIT_CONFIG_SYSTEM"] = Path.Combine(temporary.FullName, "no-system-configuration"),
            };
            if (emptyPath)
            {
                environment["PATH"] = temporary.CreateSubdirectory("no-programs").FullName;
            }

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
