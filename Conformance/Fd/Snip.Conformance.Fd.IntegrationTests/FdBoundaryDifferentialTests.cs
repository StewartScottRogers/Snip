namespace Snip.Conformance.Fd;

/// <summary>
/// Compares <c>snip find</c> with the pinned fd 10.5.2 on repetitions before a word boundary in patterns that only .NET's engine that backtracks can run,
/// which does not always give back a character of them (ADR-0441).
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class FdBoundaryDifferentialTests
{
    private static readonly string SnipExecutablePath = Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("[^a-z]+\\b-\\b{start}")]
    [DataRow("[^a-z]+\\b-x\\b{end}")]
    [DataRow("\\W+\\B-\\b{start}")]
    [DataRow("-+\\B-\\b{start}")]
    [DataRow("[^a-z]+\\b-")]
    public async Task Find_RepetitionBeforeABoundary_MatchesFd(string pattern)
    {
        string? fd = UpstreamEnvironment.Find("fd", Environment.GetEnvironmentVariable);
        if (fd is null)
        {
            Assert.Inconclusive($"fd is not installed: set {UpstreamEnvironment.VariableName("fd")} with Set-DifferentialEnvironment.ps1.");
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-fd-boundary-");
        try
        {
            DifferentialCase differentialCase = new(["find"], ["-j1", pattern])
            {
                Environment = new Dictionary<string, string?> { ["LS_COLORS"] = null, ["NO_COLOR"] = null },
            };
            FixtureTreeBuilder fixture = new FixtureTreeBuilder().AddFile("aa 12-x", string.Empty).AddFile("other", string.Empty).AddDirectory("folder").AddFile("folder/ab---cd", string.Empty);
            DifferentialOutcome outcome = await new DifferentialHarness(new ChildProcessRunner(), fd, SnipExecutablePath)
                .RunAsync(differentialCase, fixture, Path.Combine(temporary.FullName, "fixture"), TestContext.CancellationToken);

            Assert.IsTrue(outcome.IsMatch, $"fd {pattern}{Environment.NewLine}{outcome.DifferenceReport}");
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }
}
