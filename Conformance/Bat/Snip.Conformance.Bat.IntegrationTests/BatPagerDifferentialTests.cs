namespace Snip.Conformance.Bat;

/// <summary>
/// Runs <c>snip view</c> and the pinned bat 0.27.0 with a pager and compares exit code, standard output and standard error byte
/// for byte. This is where snip view starts a real pager; which command line it builds is unit-tested (BatCommandPagerTests).
/// </summary>
/// <remarks>
/// git stands in for the pager, because every machine that builds Snip has it: <c>git hash-object --stdin</c> answers the hash
/// of what it is given and <c>git stripspace</c> the text itself. Output goes to a pipe, so no pager waits for a key; less, where
/// a machine has it, copies its input then, and where there is none both programs warn.
/// </remarks>
[TestClass]
[TestCategory("Integration")]
public sealed class BatPagerDifferentialTests
{
    private const string EmptyConfigFile = "empty-config";

    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    private static readonly FixtureTreeBuilder Fixture = new FixtureTreeBuilder()
        .AddFile(EmptyConfigFile, string.Empty)
        .AddFile("a.txt", "a\nb\n")
        .AddFile("planted", "#!/bin/sh\necho planted\n")
        .AddFile("planted.bat", "@echo planted [%*]\r\n")
        .AddFile("u.txt", "é ─ 日本\n")
        .AddFile("long.txt", string.Concat(Enumerable.Range(1, 40_000).Select(line => $"line {line}\n")));

    private static readonly Dictionary<string, string?> Environment = new()
    {
        ["BAT_CONFIG_PATH"] = EmptyConfigFile,
        ["BAT_CONFIG_DIR"] = "no-config",
        ["BAT_CACHE_PATH"] = "no-cache",
        ["BAT_OPTS"] = null,
        ["BAT_PAGER"] = null,
        ["BAT_PAGING"] = null,
        ["BAT_STYLE"] = null,
        ["BAT_TABS"] = null,
        ["BAT_THEME"] = null,
        ["BAT_THEME_DARK"] = null,
        ["BAT_THEME_LIGHT"] = null,
        ["BAT_WIDTH"] = null,
        ["LESS"] = null,
        ["LESSOPEN"] = null,
        ["NO_COLOR"] = null,
        ["PAGER"] = null,
    };

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("git hash-object --stdin", "a.txt")]
    [DataRow("git hash-object --stdin", "long.txt")]
    [DataRow("git stripspace", "u.txt")]
    [DataRow("git stripspace", "long.txt")]
    [DataRow("git --no-such-option", "a.txt")]
    [DataRow("snip-no-such-pager -x", "a.txt")]
    [DataRow("bat", "a.txt")]
    [DataRow("'git", "a.txt")]
    [DataRow("", "a.txt")]
    [DataRow("less", "a.txt")]
    public async Task PagerOption_MatchesBat(string pager, string argument) =>
        await AssertMatchesBatAsync(["--paging=always", "--pager", pager, argument], Environment);

    [TestMethod]
    [DataRow("BAT_PAGER")]
    [DataRow("PAGER")]
    public async Task PagerVariable_MatchesBat(string variable) =>
        await AssertMatchesBatAsync(["--paging=always", "a.txt"], new Dictionary<string, string?>(Environment) { [variable] = "git hash-object --stdin" });

    [TestMethod]
    [DataRow("--paging=always a.txt")]
    [DataRow("--paging=always -pp a.txt")]
    [DataRow("-pp --paging=always --pager=nosuch a.txt")]
    [DataRow("--help")]
    [DataRow("-h --pager=nosuch")]
    [DataRow("-h --pager=bat")]
    public async Task DefaultPagerAndHelp_MatchesBat(string commandLine) =>
        await AssertMatchesBatAsync(commandLine.Split(' '), Environment);

    [TestMethod]
    [DataRow("--paging=always --set-terminal-title a.txt u.txt")]
    [DataRow("--paging=always --set-terminal-title missing.txt")]
    [DataRow("--paging=always --set-terminal-title --list-languages -r 1:1")]
    [DataRow("--paging=always --set-terminal-title -pp a.txt")]
    [DataRow("--set-terminal-title a.txt")]
    public async Task SetTerminalTitle_MatchesBat(string commandLine) =>
        await AssertMatchesBatAsync(["--pager=git stripspace", .. commandLine.Split(' ')], Environment);

    /// <summary>A pager that is only in the current directory does not run, unless PATH names that directory; the file name of a batch file's argument runs nothing (ADR-0380).</summary>
    /// <param name="searchPath">The value of PATH; null leaves it as it is.</param>
    /// <param name="pager">The pager.</param>
    [TestMethod]
    [DataRow(null, "planted.bat")]
    [DataRow(null, "planted")]
    [DataRow("", "planted.bat")]
    [DataRow(".", "planted.bat")]
    [DataRow(".", "planted.bat 'a&b' '%OS%' 'c d'")]
    public async Task PagerOfTheCurrentDirectory_MatchesBat(string? searchPath, string pager)
    {
        Dictionary<string, string?> environment = new(Environment) { ["NoDefaultCurrentDirectoryInExePath"] = null };
        if (searchPath is not null)
        {
            environment["PATH"] = searchPath;
        }

        await AssertMatchesBatAsync(["--paging=always", "--pager", pager, "a.txt"], environment);
    }

    private async Task AssertMatchesBatAsync(IReadOnlyList<string> arguments, IReadOnlyDictionary<string, string?> environment)
    {
        string? bat = UpstreamEnvironment.Find("bat", System.Environment.GetEnvironmentVariable);
        if (bat is null)
        {
            Assert.Inconclusive($"bat is not installed: set {UpstreamEnvironment.VariableName("bat")} with Set-DifferentialEnvironment.ps1.");
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-bat-pager-");
        try
        {
            DifferentialOutcome outcome = await new DifferentialHarness(new ChildProcessRunner(), bat, SnipExecutablePath).RunAsync(
                new DifferentialCase(["view"], arguments) { Environment = environment },
                Fixture,
                Path.Combine(temporary.FullName, "fixture"),
                TestContext.CancellationToken);
            Assert.IsTrue(outcome.IsMatch, $"bat {string.Join(' ', arguments)}{System.Environment.NewLine}{outcome.DifferenceReport}");
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }
}
