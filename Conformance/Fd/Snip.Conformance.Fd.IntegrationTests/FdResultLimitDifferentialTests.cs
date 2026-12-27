using System.Text;

namespace Snip.Conformance.Fd;

/// <summary>
/// Runs <c>snip find</c> and the pinned fd 10.5.2 on one tree with <c>-q</c>, <c>--max-results</c>, <c>-1</c> and
/// <c>--max-buffer-time</c>, and compares exit code, standard error and the lines of standard output.
/// </summary>
/// <remarks>
/// The lines are sorted first, because fd's walk order is not stable. Which of several matches fd keeps is not stable either, so a
/// limit below the number of matches is used only where one entry matches, and where only the number of lines is compared.
/// </remarks>
[TestClass]
[TestCategory("Integration")]
public sealed class FdResultLimitDifferentialTests
{
    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task Quiet_MatchesFd() => await AssertMatchFdAsync(
    [
        ["-q", "txt"], ["-q", "absent"], ["--quiet", "txt"], ["--has-results", "absent"], ["-qq", "txt"], ["-q", "--has-results", "txt"],
        ["-q", "-1", "txt"], ["-1", "-q", "absent"], ["--max-results", "2", "-q", "-1", "txt"], ["-q", "--batch-size", "2", "txt"],
        ["-q", "-0", "txt"], ["-q", "--format", "{}", "txt"], ["-q", "-c", "always", "txt"], ["-q", "--strip-cwd-prefix", "txt"],
        ["-q", "--show-errors", "absent"], ["-q", "txt", "nodir", "."], ["-q", "absent", "nodir", "."], ["-q", "txt", "nodir"], ["-q", "("],
        ["-q", "--max-buffer-time", "0", "txt"],
    ]);

    [TestMethod]
    public async Task LimitThatLeavesNothingOut_MatchesFd() => await AssertMatchFdAsync(
    [
        ["--max-results", "0", "txt"], ["--max-results=9", "txt"], ["--max-results", "1", "one"], ["-1", "one"], ["-1", "-1", "one"],
        ["-1", "--max-results", "9", "txt"], ["--max-results", "9", "-1", "one"], ["-1", "--batch-size", "2", "one"], ["-1", "absent"],
        ["--max-results", "0", "--batch-size", "2", "txt"], ["--max-buffer-time", "0", "txt"], ["--max-buffer-time=+5", "--max-buffer-time", "1000", "txt"],
    ]);

    [TestMethod]
    public async Task LimitBelowTheMatches_PrintsAsManyLinesAsFd() => await AssertMatchFdAsync(
    [
        ["--max-results", "1", "txt"], ["--max-results", "3", "txt"], ["-1", "txt"], ["--max-results", "1", "-1", "txt"],
        ["-1", "--max-results", "2", "txt"], ["--max-results", "2", "txt", "a", "other"],
    ], compareNamesOfResults: false);

    [TestMethod]
    public async Task CommandLineFdRefuses_MatchesFd() => await AssertMatchFdAsync(
    [
        ["--max-results"], ["--max-results", "x"], ["--max-results", ""], ["--max-results", "-1"], ["--quiet=1"], ["-q=1"], ["-1=1"], ["--=1"],
        ["--max-buffer-time"], ["--max-buffer-time", "x"], ["--max-buffer-time", "-1"],
        ["-q", "--max-results", "1", "a"], ["--max-results", "1", "-q", "a"], ["-q", "--max-results", "0"], ["-q", "-1", "--max-results", "2"],
        ["--max-results", "1", "-q", "--max-results", "2"], ["-q", "--max-results", "1", "-q"],
        ["-q", "-x", "echo"], ["-x", "echo", ";", "-q"], ["-q", "-X", "echo"], ["-X", "echo", ";", "-q"], ["-1", "-x", "echo"],
        ["-x", "echo", ";", "-1"], ["-1", "-X", "echo"], ["--max-results", "1", "-x", "echo"], ["-x", "echo", ";", "--max-results", "1"],
        ["--max-results", "1", "-X", "echo"], ["--max-results", "0", "-x", "echo", "{}", ";", "a"], ["--max-results", "1", "-x", "echo", ";", "-q"],
        ["-q", "-x", "echo", ";", "--max-results", "1"], ["-1", "-x", "echo", ";", "-X", "echo"], ["-1", "-X", "echo", ";", "-x", "echo"],
        ["-x", "echo", ";", "-X", "echo", ";", "-q"], ["-x", "echo", ";", "-1", "-X", "echo"], ["-x", "echo", ";", "-q", "-1"],
        ["--max-results", "1", "-q", "-x", "echo"], ["-1", "-q", "-x", "echo"], ["-q", "-g", "-x", "echo", ";", "-F"],
        ["--batch-size", "2", "-q", "--max-results", "1"], ["-q", "--batch-size", "2", "-x", "echo"], ["-x", "echo", ";", "-q", "--batch-size", "2"],
        ["--batch-size", "2", "-x", "echo", ";", "-1"], ["--batch-size", "2", "-1", "-g", "-F"], ["--batch-size", "2", "-g", "-F", "-q"],
        ["-q", "--batch-size", "2", "--exact-depth", "1", "-d", "1"],
        ["-q", "--nope"], ["-1", "--nope"], ["--max-results", "1", "--nope"], ["--max-buffer-time", "1", "--nope"], ["--max-result", "1"], ["--list-detail"], ["-H", "--relative-pat"],
    ]);

    private static FixtureTreeBuilder CreateFixture()
    {
        FixtureTreeBuilder fixture = new();
        foreach (string file in new[] { "one.txt", "a/two.txt", "a/b/three.txt", "other/four.txt" })
        {
            fixture.AddFile(file, "x");
        }

        return fixture;
    }
    private static string[] SortedLines(ProcessResult result) =>
        [.. Encoding.UTF8.GetString(result.StandardOutput.Span).Split('\n').Order(StringComparer.Ordinal)];

    private async Task AssertMatchFdAsync(string[][] commandLines, bool compareNamesOfResults = true)
    {
        string? fd = UpstreamEnvironment.Find("fd", System.Environment.GetEnvironmentVariable);
        if (fd is null)
        {
            Assert.Inconclusive($"fd is not installed: set {UpstreamEnvironment.VariableName("fd")} with Set-DifferentialEnvironment.ps1.");
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-fd-limit-");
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
                if (compareNamesOfResults)
                {
                    CollectionAssert.AreEqual(SortedLines(outcome.Upstream), SortedLines(outcome.Snip), $"{situation}{System.Environment.NewLine}{outcome.DifferenceReport}");
                }
                else
                {
                    Assert.HasCount(SortedLines(outcome.Upstream).Length, SortedLines(outcome.Snip), $"{situation}{System.Environment.NewLine}{outcome.DifferenceReport}");
                }
            }
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }
}
