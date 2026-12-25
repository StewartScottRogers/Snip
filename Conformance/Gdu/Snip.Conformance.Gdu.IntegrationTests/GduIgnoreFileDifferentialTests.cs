using System.Text;

namespace Snip.Conformance.Gdu;

/// <summary>
/// Gives <c>snip disk</c> and the pinned gdu 6.0.0 the same <c>-X</c> and <c>-G</c> files, with lines around the longest that Go's
/// <c>bufio.Scanner</c> takes and the longest path that Windows takes, and compares exit code, standard output and standard error.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class GduIgnoreFileDifferentialTests
{
    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow(300, "\nkeep\n.*keep\n")]
    [DataRow(40_000, "\nkeep\n.*keep\n")]
    [DataRow(65_535, "")]
    [DataRow(65_535, "\nkeep\n.*keep\n")]
    [DataRow(65_536, "")]
    [DataRow(65_536, "\nkeep\n.*keep\n")]
    [DataRow(65_537, "\n")]
    [DataRow(65_534, "\r\nkeep\r\n.*keep\r\n")]
    [DataRow(65_535, "\r\n")]
    [DataRow(100_000, "\n(")]
    public async Task IgnoreFile_LongLine_MatchesGdu(int length, string rest) =>
        await CompareAsync(Encoding.UTF8.GetBytes(new string('a', length) + rest));

    [TestMethod]
    [DataRow("(\n{0}")]
    [DataRow("keep\n.*keep\n{0}\n(")]
    [DataRow("#{0}\n.*keep")]
    [DataRow("a\0b\nkeep\n.*keep")]
    [DataRow("\uFEFF.*keep")]
    [DataRow(".*keep\ra")]
    [DataRow("\u00A0.*keep\u2028\nkeep")]
    [DataRow("")]
    public async Task IgnoreFile_OddLine_MatchesGdu(string text) =>
        await CompareAsync(Encoding.UTF8.GetBytes(text.Replace("{0}", new string('a', 70_000), StringComparison.Ordinal)));

    /// <summary>The pattern matches the directory only through its absolute twin, which gdu cannot make of the longer ones on Windows.</summary>
    [TestMethod]
    [DataRow(100)]
    [DataRow(32_000)]
    [DataRow(32_767)]
    [DataRow(40_000)]
    public async Task IgnoreFile_PatternThatOnlyItsAbsoluteTwinMatches_MatchesGdu(int length) =>
        await CompareAsync(Encoding.UTF8.GetBytes("t/x" + string.Concat(Enumerable.Repeat("(?:)", length / 4))));

    [TestMethod]
    [DataRow("-i", "   ")]
    [DataRow("-X", " ")]
    [DataRow("-G", " ")]
    [DataRow("-f", " ")]
    [DataRow("-I", "   ")]
    [DataRow("-X", "t")]
    [DataRow("-G", "t")]
    public async Task Option_OddValue_MatchesGdu(string option, string value) => await CompareAsync([], [option, value]);

    private async Task CompareAsync(byte[] content)
    {
        await CompareAsync(content, ["-X", "ignored"]);
        await CompareAsync(content, ["-G", "ignored"]);
    }

    private async Task CompareAsync(byte[] content, string[] options)
    {
        string? gdu = UpstreamEnvironment.Find("gdu", Environment.GetEnvironmentVariable);
        if (gdu is null)
        {
            Assert.Inconclusive($"gdu is not installed: set {UpstreamEnvironment.VariableName("gdu")} with Set-DifferentialEnvironment.ps1.");
        }

        using FixtureTree fixture = new FixtureTreeBuilder()
            .AddFile("empty.yaml", string.Empty)
            .AddFile("ignored", content)
            .AddFileOfSize("t/x/file", 1000)
            .AddFileOfSize("t/keep/file", 2000)
            .WriteTo(Path.Combine(Path.GetTempPath(), $"snip-conformance-gdu-ignore-{Guid.NewGuid():N}"));

        Assert.AreEqual(await RunAsync(fixture, gdu, [], options), await RunAsync(fixture, SnipExecutablePath, ["disk"], options), options[0]);
    }

    private async Task<string> RunAsync(FixtureTree fixture, string program, string[] subcommand, string[] options)
    {
        ProcessCommand command = new(program, [.. subcommand, "--config-file", "empty.yaml", "-npa", .. options, "t"], fixture.RootPath);
        ProcessResult result = await new ChildProcessRunner().RunAsync(command, TestContext.CancellationToken);
        return $"{result.ExitCode}\n{Encoding.UTF8.GetString(result.StandardOutput.Span)}\n{Encoding.UTF8.GetString(result.StandardError.Span)}";
    }
}
