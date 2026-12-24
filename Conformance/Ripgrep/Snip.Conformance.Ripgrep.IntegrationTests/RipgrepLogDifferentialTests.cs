using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Conformance.Ripgrep;

/// <summary>
/// Compares <c>snip search --debug</c> and <c>--trace</c> with the pinned rg 16.0.0 (<see cref="RipgrepComparer" />). Of
/// rg's standard error the messages that ADR-0322 leaves out are taken away first; everything else must be the same.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed partial class RipgrepLogDifferentialTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("hello")]
    [DataRow("hello", ".")]
    [DataRow("hello", "src", "docs", "src")]
    [DataRow("hello", "src/main.rs")]
    [DataRow("--files")]
    [DataRow("--files", "--hidden", "--no-ignore-vcs")]
    [DataRow("-uu", "hello")]
    [DataRow("-c", "hello")]
    [DataRow("--files", "--ignore-file", "paths.txt", "--ignore-file", "nosuch", "data")]
    [DataRow("--files", "-trust", "-Tmd")]
    [DataRow("--files", "-g", "*.txt", "-g", "!/data/", "--iglob", "!ONE")]
    [DataRow("--files", "--max-filesize", "20")]
    [DataRow("--files", "--max-depth", "1")]
    [DataRow("--no-messages", "hello")]
    [DataRow("--no-config", "hello", "src")]
    [DataRow("--hyperlink-format", "vscode", "hello", "src")]
    [DataRow("-m0", "hello")]
    public async Task Log_InPathOrder_MatchesRg(params string[] arguments)
    {
        await AssertLogMatchesAsync(new RipgrepRun(["--sort", "path", "--debug", .. arguments]), inOrder: true);
        await AssertLogMatchesAsync(new RipgrepRun(["--sort", "path", "--debug", "--trace", .. arguments]), inOrder: true);
    }

    [TestMethod]
    [DataRow("--debug", "hello")]
    [DataRow("--trace", "hello", "src", "docs")]
    [DataRow("--trace", "-j3", "--files", "--hidden")]
    public async Task Log_OnSeveralThreads_HasTheSameLines(params string[] arguments) =>
        await AssertLogMatchesAsync(new RipgrepRun(arguments), inOrder: false);

    [TestMethod]
    [DataRow("--debug")]
    [DataRow("--debug", "--type-list")]
    [DataRow("--trace", "--generate", "man")]
    [DataRow("--debug", "--version")]
    [DataRow("--debug", "-j1", "hello(")]
    [DataRow("--debug", "-g", "{x", "hello")]
    [DataRow("--debug", "-tnosuch", "hello")]
    [DataRow("--debug", "-E", "nosuch", "hello")]
    public async Task Log_WithoutASearch_MatchesRg(params string[] arguments) => await AssertLogMatchesAsync(new RipgrepRun(arguments), inOrder: true);

    [TestMethod]
    [DataRow("ripgreprc", "--debug", "hello", "src")]
    [DataRow("ripgreprc", "--debug")]
    [DataRow("nosuch", "--debug")]
    [DataRow("nosuch", "--debug", "hello", "src")]
    [DataRow("", "--trace", "hello", "src")]
    public async Task Log_WithAConfigFile_MatchesRg(string config, params string[] arguments) => await AssertLogMatchesAsync(
        new RipgrepRun(["--sort", "path", .. arguments]) { Environment = new Dictionary<string, string> { ["RIPGREP_CONFIG_PATH"] = config } }, inOrder: true);

    [TestMethod]
    public async Task Log_OfStandardInput_MatchesRg() =>
        await AssertLogMatchesAsync(new RipgrepRun("--trace", "hello") { StandardInput = "hello\n" }, inOrder: true);

    private async Task AssertLogMatchesAsync(RipgrepRun run, bool inOrder)
    {
        DifferentialOutcome outcome = await RipgrepComparer.CompareAsync(TestContext, run);
        string[] upstream = Lines(outcome.Upstream);
        string[] snip = Lines(outcome.Snip);
        if (!inOrder)
        {
            Array.Sort(upstream, StringComparer.Ordinal);
            Array.Sort(snip, StringComparer.Ordinal);
        }

        Assert.AreEqual(outcome.Upstream.ExitCode, outcome.Snip.ExitCode, run.ToString());
        Assert.AreEqual(string.Join('\n', upstream), string.Join('\n', snip), run.ToString());
        if (inOrder)
        {
            Assert.IsTrue(outcome.Upstream.StandardOutput.Span.SequenceEqual(outcome.Snip.StandardOutput.Span), run.ToString());
        }
    }

    private static string[] Lines(ProcessResult result) => [.. Encoding.UTF8.GetString(result.StandardError.Span).Split('\n').Where(line => !LeftOut().IsMatch(line))];

    [GeneratedRegex(@"^rg: (DEBUG|TRACE)\|((globset|grep_regex|grep_searcher)[a-z_:]*\||grep_cli\||rg::flags::hiargs\|[^:]*:(400|1456|1461):)", RegexOptions.CultureInvariant)]
    private static partial Regex LeftOut();
}
