namespace Snip.Conformance.Fd;

/// <summary>
/// Runs <c>snip find -x</c> and the pinned fd 10.5.2 with programs of the fixture, which is the current directory of both, and compares exit
/// code, standard output and standard error byte for byte: neither runs a program that is only there (ADR-0380).
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class FdProgramSearchDifferentialTests
{
    // Not executable outside Windows, where .NET's own search takes it all the same and then says that it may not be run.
    private static readonly FixtureTreeBuilder Fixture = new FixtureTreeBuilder()
        .AddFile("planted", "#!/bin/sh\necho planted\n")
        .AddFile("planted.bat", "@echo planted\r\n")
        .AddFile("arguments.bat", "@echo [%*]\r\n")
        .AddFile("sub/planted.bat", "@echo planted in sub\r\n")
        .AddFile("one.txt", "1")
        .AddFile("a&b.md", "2")
        .AddFile("c%OS%d^e!f.csv", "3");

    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("planted")]
    [DataRow("planted.bat")]
    [DataRow("./planted")]
    [DataRow("")]
    public async Task ProgramOfTheCurrentDirectory_MatchesFd(string program) => await AssertMatchesFdAsync(null, "-e", "txt", "-x", program);

    [TestMethod]
    [DataRow("")]
    [DataRow(".")]
    [DataRow("sub")]
    public async Task CurrentOrRelativeDirectoryInPath_MatchesFd(string searchPath) => await AssertMatchesFdAsync(searchPath, "-e", "txt", "-x", "planted.bat");

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("md")]
    [DataRow("csv")]
    public async Task FileNameGivenToABatchFile_RunsNothing_MatchesFd(string extension) =>
        await AssertMatchesFdAsync(null, "-e", extension, "-x", @".\arguments.bat", "{}", "x y", "say \"hi\"", @"end\", "%OS%");

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public async Task LineBreakGivenToABatchFile_MatchesFd() => await AssertMatchesFdAsync(null, "-e", "txt", "-x", @".\arguments.bat", "a\nb");

    private async Task AssertMatchesFdAsync(string? searchPath, params string[] arguments)
    {
        string? fd = UpstreamEnvironment.Find("fd", Environment.GetEnvironmentVariable);
        if (fd is null)
        {
            Assert.Inconclusive($"fd is not installed: set {UpstreamEnvironment.VariableName("fd")} with Set-DifferentialEnvironment.ps1.");
        }

        // With this variable, which some shells set, Windows leaves the current directory out by itself.
        Dictionary<string, string?> environment = new() { ["NoDefaultCurrentDirectoryInExePath"] = null };
        if (searchPath is not null)
        {
            environment["PATH"] = searchPath;
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-fd-program-");
        try
        {
            DifferentialOutcome outcome = await new DifferentialHarness(new ChildProcessRunner(), fd, SnipExecutablePath).RunAsync(
                new DifferentialCase(["find"], arguments) { Environment = environment },
                Fixture,
                Path.Combine(temporary.FullName, "fixture"),
                TestContext.CancellationToken);
            Assert.IsTrue(outcome.IsMatch, $"fd {string.Join(' ', arguments)}{Environment.NewLine}{outcome.DifferenceReport}");
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }
}
