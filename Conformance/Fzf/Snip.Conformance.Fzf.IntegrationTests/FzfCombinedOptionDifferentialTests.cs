namespace Snip.Conformance.Fzf;

/// <summary>
/// Runs <c>snip fuzzy</c> and the pinned fzf 0.76.0 with options that fzf checks only once all are read, and compares
/// exit code, standard output and standard error byte for byte.
/// </summary>
/// <remarks>
/// Every case runs filter mode on empty input, or fails before reading it. Both programs get
/// <c>FZF_DEFAULT_OPTS</c> and <c>FZF_DEFAULT_OPTS_FILE</c> set empty.
/// </remarks>
[TestClass]
[TestCategory("Integration")]
public sealed class FzfCombinedOptionDifferentialTests
{
    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("--spinner=\u200b")]
    [DataRow("--spinner=a\t")]
    [DataRow("--scrollbar=abc")]
    [DataRow("--scrollbar=\u4e2d")]
    [DataRow("--height=~40%", "--margin=1%")]
    [DataRow("--height=~40%", "--padding=1%")]
    [DataRow("--height=~40%", "--margin=1%", "--tmux")]
    [DataRow("--color=nth:1")]
    [DataRow("--color=nth:bold")]
    [DataRow("--border=inline")]
    [DataRow("--style=full:inline")]
    [DataRow("--header-border=inline", "--header-lines-border=sharp")]
    [DataRow("--header-border=inline", "--header-lines-border=none")]
    public async Task CombinedOptions_AreCheckedAsFzfChecksThem(params string[] options)
    {
        string? fzf = UpstreamEnvironment.Find("fzf", System.Environment.GetEnvironmentVariable);
        if (fzf is null)
        {
            Assert.Inconclusive($"fzf is not installed: set {UpstreamEnvironment.VariableName("fzf")} with Set-DifferentialEnvironment.ps1.");
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-fzf-");
        try
        {
            DifferentialCase differentialCase = new(["fuzzy"], ["--filter=", .. options])
            {
                StandardInput = Array.Empty<byte>(),
                Environment = new Dictionary<string, string?> { ["FZF_DEFAULT_OPTS"] = string.Empty, ["FZF_DEFAULT_OPTS_FILE"] = string.Empty },
            };
            DifferentialOutcome outcome = await new DifferentialHarness(new ChildProcessRunner(), fzf, SnipExecutablePath)
                .RunAsync(differentialCase, new FixtureTreeBuilder(), Path.Combine(temporary.FullName, "fixture"), TestContext.CancellationToken);
            Assert.IsTrue(outcome.IsMatch, outcome.DifferenceReport);
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }
}
