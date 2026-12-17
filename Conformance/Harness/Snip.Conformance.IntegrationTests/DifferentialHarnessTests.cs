namespace Snip.Conformance;

/// <summary>Runs the whole harness over real processes, with git in the upstream's place.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class DifferentialHarnessTests
{
    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    private static readonly FixtureTreeBuilder Fixture = new FixtureTreeBuilder().AddFile("a.txt", "hello\n");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task RunAsync_SameProgramOnTheFixture_Matches()
    {
        DifferentialOutcome outcome = await RunAsync("git", new DifferentialCase([], ["hash-object", "--no-filters", "a.txt"]));

        Assert.IsTrue(outcome.IsMatch, outcome.DifferenceReport);
        Assert.AreEqual(0, outcome.Snip.ExitCode);
        Assert.AreEqual(41, outcome.Snip.StandardOutput.Length);
    }

    [TestMethod]
    public async Task RunAsync_SnipAgainstAnotherProgram_ReportsTheDifference()
    {
        DifferentialOutcome outcome = await RunAsync(SnipExecutablePath, new DifferentialCase([], ["--version"]));

        Assert.AreEqual(0, outcome.Snip.ExitCode);
        Assert.IsFalse(outcome.IsMatch);
        Assert.Contains("  - git version ", outcome.DifferenceReport);
        Assert.Contains("  + snip ", outcome.DifferenceReport);
    }

    private async Task<DifferentialOutcome> RunAsync(string snipExecutablePath, DifferentialCase differentialCase)
    {
        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-");
        try
        {
            return await new DifferentialHarness(new ChildProcessRunner(), "git", snipExecutablePath)
                .RunAsync(differentialCase, Fixture, Path.Combine(temporary.FullName, "fixture"), TestContext.CancellationToken);
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }
}
