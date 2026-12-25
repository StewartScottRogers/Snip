using Snip.Conformance.Miller;

namespace Snip.Conformance.Bat;

/// <summary>
/// Compares what <c>snip view</c> and the pinned bat.exe 0.27.0 make of wildcards in a command line that is passed on as <c>cmd.exe</c> passes it
/// (ADR-0433): exit code, standard output and standard error.
/// </summary>
[TestClass]
[TestCategory("Integration")]
[OSCondition(OperatingSystems.Windows)]
public sealed class BatWildcardDifferentialTests
{
    private static readonly string SnipExecutablePath = Path.Combine(AppContext.BaseDirectory, "snip.exe");

    private static readonly FixtureTreeBuilder Files = new FixtureTreeBuilder()
        .AddFile("empty-config", string.Empty)
        .AddFile("a.txt", "a\n")
        .AddFile("B.txt", "B\n")
        .AddFile("C.TXT", "C\n")
        .AddFile(".hidden.txt", "hidden\n")
        .AddFile("with space.txt", "space\n")
        .AddFile("[x].txt", "brackets\n")
        .AddFile("é.txt", "accent\n")
        .AddFile("b.rs", "fn b() {}\n")
        .AddFile("one/c.txt", "one\n")
        .AddFile("one/deep/d.txt", "deep\n")
        .AddFile("two/c.txt", "two\n")
        .AddFile(".dot/e.txt", "dot\n");

    private static readonly Dictionary<string, string?> Environment = new()
    {
        ["BAT_CONFIG_PATH"] = "empty-config",
        ["BAT_CONFIG_DIR"] = "no-config",
        ["BAT_CACHE_PATH"] = "no-cache",
        ["BAT_OPTS"] = null,
        ["BAT_PAGER"] = null,
        ["BAT_PAGING"] = null,
        ["BAT_STYLE"] = null,
        ["BAT_THEME"] = null,
        ["NO_COLOR"] = null,
        ["PAGER"] = null,
    };

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("*.txt")]
    [DataRow("\"*.txt\"")]
    [DataRow("nomatch*")]
    [DataRow("*.txt \"b*.rs\" b*.rs a.txt")]
    [DataRow("\"with s\"*")]
    [DataRow("with s*")]
    [DataRow("\"[x]\"*")]
    [DataRow("[x].txt")]
    [DataRow("[!a]*.TXT")]
    [DataRow("[a-c]*.txt")]
    [DataRow("??.txt")]
    [DataRow("É.txt [é]*")]
    [DataRow("./*.txt")]
    [DataRow("one//*.txt")]
    [DataRow("one\\*/*.txt")]
    [DataRow("*/c.txt")]
    [DataRow("**/*.txt")]
    [DataRow("**")]
    [DataRow(".*")]
    [DataRow("one/*")]
    [DataRow("one*/")]
    [DataRow("a** *** [a a**/b")]
    [DataRow("-n -- *.rs")]
    [DataRow("-r *.rs a.txt")]
    [DataRow("--style=* a.txt")]
    [DataRow("--file-name b.r? a.txt")]
    [DataRow("--bogus*")]
    [DataRow("cache *.rs")]
    [DataRow("\"a\"\".txt\" \"a.txt\\\\\"b.rs *.rs", DisplayName = "quotes that .NET splits otherwise")]
    public async Task CommandLine_MatchesBat(string commandLine) => await AssertMatchesBatAsync(commandLine);

    [TestMethod]
    public async Task ExtendedPathWithoutAWildcard_MatchesBat()
    {
        string file = Path.Combine(System.Environment.SystemDirectory, "drivers", "etc", "hosts");

        await AssertMatchesBatAsync($@"\\?\{file} {file[..^1]}?");
    }

    private async Task AssertMatchesBatAsync(string commandLine)
    {
        string? bat = UpstreamEnvironment.Find("bat", System.Environment.GetEnvironmentVariable);
        if (bat is null)
        {
            Assert.Inconclusive($"bat is not installed: set {UpstreamEnvironment.VariableName("bat")} with Set-DifferentialEnvironment.ps1.");
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-bat-wildcards-");
        try
        {
            DifferentialOutcome outcome = await new DifferentialHarness(new RawCommandLineRunner(), bat, SnipExecutablePath).RunAsync(
                new DifferentialCase(["view"], [commandLine]) { Environment = Environment },
                Files,
                Path.Combine(temporary.FullName, "fixture"),
                TestContext.CancellationToken);

            Assert.IsTrue(outcome.IsMatch, $"bat {commandLine}{System.Environment.NewLine}{outcome.DifferenceReport}");
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }
}
