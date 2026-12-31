using System.Text;

namespace Snip.Conformance.Diff;

/// <summary>Runs <c>snip diff</c> and the pinned GNU diff 3.12 on the same files and compares exit code, standard output and standard error byte for byte.</summary>
public abstract class DiffDifferentialCases
{
    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    public TestContext TestContext { get; set; } = null!;

    /// <summary>Lines written as words, a dot for an empty one.</summary>
    protected static string Lines(string words) =>
        string.Concat(words.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(word => (word == "." ? string.Empty : word) + "\n"));

    protected static FixtureTreeBuilder Files(string old, string @new) => new FixtureTreeBuilder().AddFile("old", old).AddFile("new", @new);

    protected Task AssertMatchesDiffAsync(FixtureTreeBuilder fixture, params string[] arguments) =>
        AssertMatchesDiffAsync(new DiffRunCase(fixture), arguments);

    protected async Task AssertMatchesDiffAsync(DiffRunCase run, params string[] arguments)
    {
        DifferentialOutcome outcome = await RunBothAsync(run, arguments);

        Assert.AreEqual(string.Empty, outcome.DifferenceReport, string.Join(' ', arguments));
    }

    /// <summary>For a command line whose words are Snip's own (ADR-0596): the same exit code and nothing on standard error.</summary>
    protected async Task AssertEndsQuietlyAsDiffDoesAsync(FixtureTreeBuilder fixture, params string[] arguments)
    {
        DifferentialOutcome outcome = await RunBothAsync(new DiffRunCase(fixture), arguments);

        Assert.AreEqual(
            (outcome.Upstream.ExitCode, 0, 0),
            (outcome.Snip.ExitCode, outcome.Upstream.StandardError.Length, outcome.Snip.StandardError.Length),
            string.Join(' ', arguments));
    }

    private async Task<DifferentialOutcome> RunBothAsync(DiffRunCase run, string[] arguments)
    {
        string? upstream = UpstreamEnvironment.Find("diffutils", Environment.GetEnvironmentVariable);
        if (upstream is null)
        {
            Assert.Inconclusive("GNU diff 3.12 is not installed: SNIP_UPSTREAM_DIFFUTILS is not set.");
        }

        string root = Path.Combine(Path.GetTempPath(), "snip-diff-" + Path.GetRandomFileName());
        DifferentialCase differentialCase = new(["diff"], arguments)
        {
            StandardInput = Encoding.UTF8.GetBytes(run.StandardInput),
            // MSYS=noglob keeps the Windows build from reading quotes in an argument itself.
            Environment = new Dictionary<string, string?> { ["TZ"] = "UTC0", ["LC_ALL"] = run.Locale, ["MSYS"] = "noglob" },
        };
        DifferentialHarness harness = new(new ProgramNameRunner(upstream), upstream, SnipExecutablePath);

        return await harness.RunAsync(differentialCase, run.Fixture, root, TestContext.CancellationToken);
    }
}
