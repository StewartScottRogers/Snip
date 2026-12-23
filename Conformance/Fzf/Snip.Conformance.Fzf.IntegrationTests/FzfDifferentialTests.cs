using System.Text;

namespace Snip.Conformance.Fzf;

/// <summary>
/// Runs <c>snip fuzzy</c> and the pinned fzf 0.76.0 on the same standard input, one test per row of the Filter mode
/// and Errors tables in Documentation/Product/Upstreams/Fzf.md, and compares exit code, standard output and standard
/// error byte for byte.
/// </summary>
/// <remarks>
/// Every case runs filter mode (<c>-f</c>), or fails before reading input: without <c>-f</c> fzf waits for a
/// terminal and never exits. Both programs get <c>FZF_DEFAULT_OPTS</c> and <c>FZF_DEFAULT_OPTS_FILE</c> set empty,
/// so the developer's own settings never reach either. The input is five plain ASCII lines that name no real file,
/// so no case depends on the platform.
/// </remarks>
[TestClass]
[TestCategory("Integration")]
public sealed class FzfDifferentialTests
{
    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    // The input Fzf.md was measured on.
    private static readonly byte[] Candidates =
        Encoding.ASCII.GetBytes("src/main.rs\nsrc/sub/lib.rs\ndocs/readme.md\ndata.json\nMain.go\n");

    // Lines whose --with-nth fields end in blanks, the last line's under a background colour.
    private static readonly byte[] BlankEndedCandidates = Encoding.ASCII.GetBytes("a b\nab\na \u001b[41m \u001b[0m\n");

    // fzf reads candidates from standard input, so the tree it runs in stays empty.
    private static readonly FixtureTreeBuilder EmptyFixture = new();

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("main")]
    [DataRow("Main")]
    [DataRow("mn")]
    [DataRow("zzz")]
    [DataRow("'rs")]
    [DataRow("^src")]
    [DataRow(".rs$")]
    [DataRow("!rs")]
    [DataRow("json | md")]
    [DataRow("(")]
    public async Task Filter_PrintsTheRankedMatches_MatchesFzf(string query) => await AssertMatchesFzfAsync("-f", query);

    [TestMethod]
    [DataRow("-i")]
    [DataRow("+i")]
    public async Task CaseOption_OverridesSmartCase_MatchesFzf(string option) =>
        await AssertMatchesFzfAsync("-f", "main", option);

    [TestMethod]
    public async Task Exact_TurnsOffFuzzyMatching_MatchesFzf() => await AssertMatchesFzfAsync("-e", "-f", "mn");

    [TestMethod]
    [DataRow("--scheme=path")]
    [DataRow("--no-sort")]
    [DataRow("--tiebreak=index")]
    public async Task Ranking_OrdersTheMatches_MatchesFzf(string option) => await AssertMatchesFzfAsync("-f", "rs", option);

    [TestMethod]
    [DataRow("--tac")]
    [DataRow("--print0")]
    [DataRow("--print-query")]
    [DataRow("--header-lines=1")]
    [DataRow("--tail=1")]
    [DataRow("-1")]
    [DataRow("-m")]
    [DataRow("--expect=ctrl-a")]
    [DataRow("--ansi")]
    [DataRow("--disabled")]
    public async Task OutputOption_ShapesWhatIsPrinted_MatchesFzf(string option) =>
        await AssertMatchesFzfAsync("-f", "main", option);

    [TestMethod]
    public async Task Select0_IsIgnoredInFilterMode_MatchesFzf() => await AssertMatchesFzfAsync("-f", "zzz", "-0");

    [TestMethod]
    [DataRow("m", "-n", "2")]
    [DataRow("main", "--with-nth=2..")]
    [DataRow("main", "--accept-nth=1")]
    [DataRow("main", "--accept-nth={1}x")]
    [DataRow("main", "--accept-nth={n}: {-1} <{2..}> \\{{1}} {q}{0}")]
    [DataRow("main", "--with-nth={1}x")]
    [DataRow("^0:main.rs$", "--with-nth={n}:{2}")]
    public async Task Fields_SplitEachLineOnTheDelimiter_MatchesFzf(string query, params string[] options) =>
        await AssertMatchesFzfAsync(["-f", query, .. options, "-d", "/"]);

    [TestMethod]
    [DataRow("--nope")]
    [DataRow("-f", "x", "--tiebreak=bogus")]
    [DataRow("-f", "x", "-n", "abc")]
    [DataRow("-f", "x", "--scheme=bad")]
    [DataRow("-f", "main", "--bind=bad")]
    [DataRow("-f", "main", "--height=abc")]
    public async Task Error_IsOneLineOnStandardErrorAndExitTwo_MatchesFzf(params string[] arguments) =>
        await AssertMatchesFzfAsync(arguments);

    [TestMethod]
    [DataRow("", "--header-lines=1", "--tail=2")]
    [DataRow("", "--header-lines=1", "--tail=1")]
    [DataRow("main", "--header-lines=1", "--tail=1")]
    public async Task HeaderLinesAndTail_AnEmptyQuerySkipsTheHeaderCountFromTheKeptLines_MatchesFzf(string query, params string[] options) =>
        await AssertMatchesFzfAsync(["-f", query, .. options]);

    [TestMethod]
    [DataRow("'a\\ ", "--with-nth=1")]
    [DataRow("'a\\ ", "--with-nth=1..")]
    [DataRow("'a\\ \\ ", "--with-nth=1..", "--ansi")]
    public async Task WithNth_MatchesTheFieldsWithoutTheirTrailingWhiteSpace_MatchesFzf(string query, params string[] options) =>
        await AssertMatchesFzfAsync(BlankEndedCandidates, new Dictionary<string, string?>(), ["-f", query, .. options]);

    [TestMethod]
    public async Task DefaultOptsError_NamesTheVariable_MatchesFzf() =>
        await AssertMatchesFzfAsync(new Dictionary<string, string?> { ["FZF_DEFAULT_OPTS"] = "--nope" }, "-f", "rs");

    [TestMethod]
    [DataRow("--print-query -f rs;x --nope")]
    [DataRow("--print-query -f a b2>c")]
    [DataRow("--print-query -f a\n--nope")]
    [DataRow("--print-query -f a(b")]
    [DataRow("--print-query -f 'a;b'\"\\t\"")]
    [DataRow("--print-query -f rs # --nope (\n--tac")]
    public async Task DefaultOpts_SplitsIntoWords_MatchesFzf(string defaultOptions) =>
        await AssertMatchesFzfAsync(new Dictionary<string, string?> { ["FZF_DEFAULT_OPTS"] = defaultOptions });

    [TestMethod]
    [DataRow("start:reload:echo x1")]
    [DataRow("start:reload-sync:echo x1")]
    [DataRow("start:reload(echo x1)+down+reload(echo x2)")]
    [DataRow("start:reload()")]
    [DataRow("load:reload:echo x1")]
    [DataRow("start:reload:echo x {q} {} {+}")]
    [DataRow("start:reload:echo x1&& exit 3")]
    [DataRow("start:reload:exit 3")]
    [DataRow("start:reload:no-such-program-here")]
    [DataRow("start:reload(echo x1&& echo x2)", "--tac")]
    [DataRow("start:reload(echo x1&& echo x2)", "--read0")]
    [DataRow("start:reload:echo x1", "--with-shell=no-such-shell -c")]
    [DataRow("start:reload:echo x1", "--print-query", "--nope")]
    public async Task StartReload_IsReadInPlaceOfStandardInput_MatchesFzf(string binding, params string[] options) =>
        await AssertMatchesFzfAsync(new Dictionary<string, string?> { ["SHELL"] = null }, ["-f", "x", "--bind", binding, .. options]);

    private Task AssertMatchesFzfAsync(params string[] arguments) =>
        AssertMatchesFzfAsync(new Dictionary<string, string?>(), arguments);

    private Task AssertMatchesFzfAsync(Dictionary<string, string?> environmentOverrides, params string[] arguments) =>
        AssertMatchesFzfAsync(Candidates, environmentOverrides, arguments);

    private async Task AssertMatchesFzfAsync(byte[] standardInput, Dictionary<string, string?> environmentOverrides, string[] arguments)
    {
        string? fzf = UpstreamEnvironment.Find("fzf", System.Environment.GetEnvironmentVariable);
        if (fzf is null)
        {
            Assert.Inconclusive($"fzf is not installed: set {UpstreamEnvironment.VariableName("fzf")} with Set-DifferentialEnvironment.ps1.");
        }

        Dictionary<string, string?> environment = new() { ["FZF_DEFAULT_OPTS"] = string.Empty, ["FZF_DEFAULT_OPTS_FILE"] = string.Empty };
        foreach (KeyValuePair<string, string?> pair in environmentOverrides)
        {
            environment[pair.Key] = pair.Value;
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-fzf-");
        try
        {
            DifferentialCase differentialCase = new(["fuzzy"], arguments) { StandardInput = standardInput, Environment = environment };
            DifferentialOutcome outcome = await new DifferentialHarness(new ChildProcessRunner(), fzf, SnipExecutablePath)
                .RunAsync(differentialCase, EmptyFixture, Path.Combine(temporary.FullName, "fixture"), TestContext.CancellationToken);
            Assert.IsTrue(outcome.IsMatch, $"fzf {string.Join(' ', arguments)}{System.Environment.NewLine}{outcome.DifferenceReport}");
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }
}
