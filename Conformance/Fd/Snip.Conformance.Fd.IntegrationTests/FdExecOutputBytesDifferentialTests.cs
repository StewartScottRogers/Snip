namespace Snip.Conformance.Fd;

/// <summary>
/// Runs <c>snip find</c> and the pinned fd 10.5.2 with <c>-x</c> and <c>-X</c> on a program that writes a file of every byte value, to
/// standard output or to standard error, and compares exit code, standard output and standard error byte for byte (ADR-0474).
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class FdExecOutputBytesDifferentialTests
{
    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("-j1", "-x", "cmd", "/c", "type", "{/}")]
    [DataRow("-j4", "-x", "cmd", "/c", "type", "{/}")]
    [DataRow("-j1", "-X", "cmd", "/c", "type", "{/}")]
    [DataRow("-j1", "-x", "cmd", "/c", "type", "{/}", "1>&2")]
    [DataRow("-j4", "-x", "cmd", "/c", "type", "{/}", "1>&2")]
    [DataRow("-j1", "-X", "cmd", "/c", "type", "{/}", "1>&2")]
    public async Task OutputThatIsNotUtf8_OnWindows_MatchesFd(params string[] arguments) => await AssertMatchesFdAsync(arguments);

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [DataRow("-j1", "-x", "cat")]
    [DataRow("-j4", "-x", "cat")]
    [DataRow("-j1", "-X", "cat")]
    [DataRow("-j1", "-x", "sh", "-c", "cat \"$1\" >&2", "sh")]
    [DataRow("-j4", "-x", "sh", "-c", "cat \"$1\" >&2", "sh")]
    [DataRow("-j1", "-X", "sh", "-c", "cat \"$1\" >&2", "sh")]
    public async Task OutputThatIsNotUtf8_OffWindows_MatchesFd(params string[] arguments) => await AssertMatchesFdAsync(arguments);

    private async Task AssertMatchesFdAsync(string[] arguments)
    {
        string? fd = UpstreamEnvironment.Find("fd", Environment.GetEnvironmentVariable);
        if (fd is null)
        {
            Assert.Inconclusive($"fd is not installed: set {UpstreamEnvironment.VariableName("fd")} with Set-DifferentialEnvironment.ps1.");
        }

        // Longer than one read of the command's output, so that the bytes arrive in pieces.
        byte[] bytes = [.. Enumerable.Range(0, 20_000).Select(index => (byte)index)];
        FixtureTreeBuilder fixture = new FixtureTreeBuilder().AddFile("every-byte.bin", bytes);
        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-fd-output-");
        try
        {
            DifferentialCase run = new(["find"], ["every", .. arguments]);
            DifferentialOutcome outcome = await new DifferentialHarness(new ChildProcessRunner(), fd, SnipExecutablePath)
                .RunAsync(run, fixture, Path.Join(temporary.FullName, "tree"), TestContext.CancellationToken);

            Assert.AreEqual(bytes.Length, outcome.Upstream.StandardOutput.Length + outcome.Upstream.StandardError.Length);
            Assert.AreEqual(string.Empty, outcome.DifferenceReport);
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }
}
