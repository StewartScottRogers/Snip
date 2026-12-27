using System.Runtime.InteropServices;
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

    // The drive's current folder, which is not its root: rg names C:.gitignore.
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public async Task Log_BelowABareDrive_MatchesRg() =>
        await AssertLogMatchesAsync(new RipgrepRun("--sort", "path", "--debug", "--files", Path.GetTempPath()[..2]), inOrder: true);

    [TestMethod]
    [DataRow("--debug", "hello")]
    [DataRow("--trace", "-j3", "--files", "--hidden")]
    public async Task Log_OnSeveralThreads_HasTheSameLines(params string[] arguments) =>
        await AssertLogMatchesAsync(new RipgrepRun(arguments), inOrder: false);

    /// <summary>
    /// Two threads of rg can each read the ignore file above both search roots before either has stored it, and rg then names
    /// it twice (measured). snip names it once, so only rg's repeats of that one line are taken away.
    /// </summary>
    [TestMethod]
    [DataRow("--trace", "hello", "src", "docs")]
    public async Task Log_OnSeveralThreadsFromTwoRoots_HasTheSameLinesButRgsRepeatsOfTheFileAbove(params string[] arguments) =>
        await AssertLogMatchesAsync(new RipgrepRun(arguments), inOrder: false, repeatedByRg: IgnoreFileAboveTheRoots());

    [TestMethod]
    [DataRow("--debug")]
    [DataRow("--debug", "--type-list")]
    [DataRow("--trace", "--generate", "man")]
    [DataRow("--debug", "--version")]
    [DataRow("--debug", "-j1", "hello(")]
    [DataRow("--debug", "-g", "{x", "hello")]
    [DataRow("--debug", "-tnosuch", "hello")]
    [DataRow("--debug", "-E", "nosuch", "hello")]
    public async Task Log_WithoutASearch_MatchesRg(params string[] arguments)
    {
        if (arguments is [.., "--version"] && RuntimeInformation.OSArchitecture != Architecture.X64)
        {
            Assert.Inconclusive("rg names the processor features of its own build, and snip those of x64: see KnownDifferences.txt.");
        }

        await AssertLogMatchesAsync(new RipgrepRun(arguments), inOrder: true);
    }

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

    private async Task AssertLogMatchesAsync(RipgrepRun run, bool inOrder, Regex? repeatedByRg = null)
    {
        DifferentialOutcome outcome = await RipgrepComparer.CompareAsync(TestContext, run);
        HashSet<string> alreadyNamed = new(StringComparer.Ordinal);
        string[] upstream = [.. Lines(outcome.Upstream).Where(line => repeatedByRg?.IsMatch(line) != true || alreadyNamed.Add(line))];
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

    [GeneratedRegex(@"^rg: DEBUG\|ignore::gitignore\|[^|]*: opened gitignore file: .*[/\\]fixture[/\\]\.gitignore$", RegexOptions.CultureInvariant)]
    private static partial Regex IgnoreFileAboveTheRoots();
}
