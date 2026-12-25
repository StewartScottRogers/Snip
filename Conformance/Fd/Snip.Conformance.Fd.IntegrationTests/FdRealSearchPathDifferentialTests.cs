using System.Text;

namespace Snip.Conformance.Fd;

/// <summary>
/// Runs <c>snip find</c> and the pinned fd 10.5.2 on search paths typed in another letter case or leading through a link, below ignore
/// files whose anchored rules name the real folders, and compares exit code, standard error and the sorted lines of standard output (BL-959).
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class FdRealSearchPathDifferentialTests
{
    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    private readonly FixtureTreeBuilder fixture = new FixtureTreeBuilder()
        .AddFile(".ignore", "/work/sub/a\n/work/link/b\n/other/in/c\n")
        .AddFile("work/.ignore", "/sub/d\n/link/e\n/sub/in/f\n")
        .AddFile("work/sub/.ignore", "/g\n")
        .AddFile("other/.gitignore", "/in/h\n")
        .AddDirectory("other/.git");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("work/SUB")]
    [DataRow("WORK/Sub/")]
    [DataRow("work/SUB/IN")]
    [DataRow("work/SUB", "work/sub")]
    [DataRow("--no-ignore-parent", "work/SUB")]
    public async Task AnotherLetterCase_MatchesFd(params string[] arguments) => await AssertMatchesFdAsync(arguments, withLinks: false);

    [TestMethod]
    [DataRow("work/link")]
    [DataRow("work/link/in")]
    [DataRow("work/up")]
    [DataRow("work/up/in")]
    [DataRow("work/up", "other", "work/link")]
    [DataRow("--no-ignore-parent", "work/up/in")]
    public async Task ThroughALink_MatchesFd(params string[] arguments) => await AssertMatchesFdAsync(arguments, withLinks: true);

    private static string[] SortedLines(ProcessResult result) => [.. Encoding.UTF8.GetString(result.StandardOutput.Span).Split('\n').Order(StringComparer.Ordinal)];

    private async Task AssertMatchesFdAsync(string[] arguments, bool withLinks)
    {
        string? fd = UpstreamEnvironment.Find("fd", Environment.GetEnvironmentVariable);
        if (fd is null)
        {
            Assert.Inconclusive($"fd is not installed: set {UpstreamEnvironment.VariableName("fd")} with Set-DifferentialEnvironment.ps1.");
        }

        foreach (string directory in new[] { "work/sub/", "work/sub/in/", "other/in/" })
        {
            foreach (char name in "abcdefghi")
            {
                fixture.AddFile(directory + name, "x");
            }
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-fd-real-");
        try
        {
            // Both programs run in an empty folder, so that a link can be made beside it.
            string tree = Path.Join(temporary.FullName, "tree");
            fixture.WriteTo(tree);
            if (withLinks)
            {
                Directory.CreateSymbolicLink(Path.Join(tree, "work", "link"), "sub");
                Directory.CreateSymbolicLink(Path.Join(tree, "work", "up"), Path.Join("..", "other"));
            }

            string[] full = [".", .. arguments.Select(argument => argument.StartsWith('-') ? argument : Path.Join(tree, argument))];
            DifferentialCase run = new(["find"], full) { Environment = new Dictionary<string, string?> { ["MSYSTEM"] = null, ["LS_COLORS"] = null } };
            DifferentialOutcome outcome = await new DifferentialHarness(new ChildProcessRunner(), fd, SnipExecutablePath)
                .RunAsync(run, new FixtureTreeBuilder(), Path.Join(temporary.FullName, "empty"), TestContext.CancellationToken);

            string line = string.Join(' ', arguments);
            Assert.AreEqual(0, outcome.Upstream.ExitCode, line);
            Assert.AreEqual(outcome.Upstream.ExitCode, outcome.Snip.ExitCode, line);
            Assert.AreEqual(Encoding.UTF8.GetString(outcome.Upstream.StandardError.Span), Encoding.UTF8.GetString(outcome.Snip.StandardError.Span), line);
            CollectionAssert.AreEqual(SortedLines(outcome.Upstream), SortedLines(outcome.Snip), $"{line}{Environment.NewLine}{outcome.DifferenceReport}");
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }
}
