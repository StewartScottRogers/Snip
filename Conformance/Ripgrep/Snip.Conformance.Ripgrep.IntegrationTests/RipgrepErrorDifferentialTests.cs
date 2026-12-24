using System.Text;

namespace Snip.Conformance.Ripgrep;

/// <summary>
/// Compares <c>snip search</c> with the pinned rg 16.0.0 on every row of the error table in
/// Documentation/Product/Upstreams/Ripgrep.md, and on more command lines rg refuses (<see cref="RipgrepComparer" />).
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class RipgrepErrorDifferentialTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow]
    [DataRow("(")]
    [DataRow("--nope", "x")]
    [DataRow("-e")]
    [DataRow("hello", "-m", "x")]
    [DataRow("--sort=nope", "hello")]
    [DataRow("--generate=nope")]
    [DataRow("-t", "nosuchtype", "hello")]
    public async Task ErrorTable_WritesTheMessageAndExitsTwo_MatchesRg(params string[] arguments) =>
        await RipgrepComparer.AssertMatchesAsync(TestContext, 2, arguments);

    [TestMethod]
    [DataRow("(", ")")]
    [DataRow("[", "]")]
    [DataRow("(a|", ")")]
    [DataRow("(?i)(", ")")]
    [DataRow("a", "*")]
    public async Task PartsInMoreThan250Others_AreRefused_MatchesRg(string open, string close) =>
        await AssertRefusedWithAnInputAsync(string.Concat(Enumerable.Repeat(open, open == "a" ? 1 : 300)) + "b" + string.Concat(Enumerable.Repeat(close, 300)));

    // rg puts each pattern in (?:), which is one level more: it accepts 249 parts in one another and refuses 250.
    [TestMethod]
    [DataRow("(", ")", 249, false)]
    [DataRow("(", ")", 250, true)]
    [DataRow("(?:", ")", 249, false)]
    [DataRow("(?:", ")", 250, true)]
    [DataRow("[", "]", 249, false)]
    [DataRow("[", "]", 250, true)]
    [DataRow("([", "])", 124, false)]
    [DataRow("([", "])", 125, true)]
    public async Task PatternNestedAroundTheLimit_IsAcceptedOrRefused_MatchesRg(string open, string close, int times, bool isRefused) =>
        await RipgrepComparer.AssertMatchesAsync(
            TestContext,
            isRefused ? 2 : 0,
            new RipgrepRun(string.Concat(Enumerable.Repeat(open, times)) + "a" + string.Concat(Enumerable.Repeat(close, times)), "data/a.txt") { StandardInput = string.Empty });

    [TestMethod]
    [DataRow("a", 299, "")]
    [DataRow("a", 300, "(")]
    [DataRow("a", 300, ")")]
    [DataRow("z-a", 300, "")]
    public async Task ClassesTooDeepAndNotValid_AreRefusedForTheirSyntax_MatchesRg(string middle, int closed, string after) =>
        await AssertRefusedWithAnInputAsync(new string('[', 300) + middle + new string(']', closed) + after);

    [TestMethod]
    [DataRow("[^\\x01-\\x{10ffff}]")]
    [DataRow("[^\\x00-\\x09\\x0b-\\x{10ffff}]")]
    public async Task NegatedClassOfOnlyARefusedCharacter_IsRefused_MatchesRg(string pattern) => await AssertRefusedWithAnInputAsync(pattern);

    [TestMethod]
    [DataRow("[", "data")]
    [DataRow("a{2,1}", "data")]
    [DataRow("(?z)", "data")]
    [DataRow("\\p{Nope}", "data")]
    [DataRow("(?=x)", "data")]
    [DataRow("-P", "(", "data")]
    [DataRow("a\\nb", "data")]
    [DataRow("a\\x00", "data")]
    [DataRow("-a", "--binary", "a\\x00", "data")]
    [DataRow("\\w{500}{5}", "data")]
    [DataRow("((a{1000}){1000}){1000}", "data")]
    [DataRow("--regex-size-limit", "10M", "\\w{500}", "data")]
    [DataRow("--regex-size-limit", "1T", "alpha", "data")]
    [DataRow("--regex-size-limit", "18446744073709551616", "alpha", "data")]
    [DataRow("--color=nope", "x")]
    [DataRow("-A", "x", "hello")]
    [DataRow("-E", "nope", "alpha", "data")]
    [DataRow("-g", "[", "hello")]
    [DataRow("--type-add", "bad", "hello")]
    [DataRow("--max-filesize", "20Q", "hello")]
    [DataRow("--path-separator", "ab", "hello")]
    [DataRow("-g", "!*", "hello")]
    [DataRow("--no-messages", "hello", "nosuch")]
    public async Task MoreErrors_WriteTheMessageAndExitTwo_MatchRg(params string[] arguments) =>
        await RipgrepComparer.AssertMatchesAsync(TestContext, 2, arguments);

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public async Task MissingPaths_GiveWindowsErrorText_MatchesRg() =>
        await AssertMissingPathsAsync("The system cannot find the file specified.");

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public async Task MissingPaths_GiveUnixErrorText_MatchesRg() =>
        await AssertMissingPathsAsync("No such file or directory");

    // rg names the operation when it searches with one thread, as it does for a lone path.
    // cmd.exe would change ^ and |, so the case has an input of its own; the path keeps it from being searched.
    private async Task AssertRefusedWithAnInputAsync(string pattern) =>
        await RipgrepComparer.AssertMatchesAsync(TestContext, 2, new RipgrepRun(pattern, "data") { StandardInput = string.Empty });

    private async Task AssertMissingPathsAsync(string systemError)
    {
        await AssertErrorAsync($"rg: nosuch: {systemError} (os error 2)\n", "hello", "src", "nosuch");
        await AssertErrorAsync($"rg: nosuchdir: IO error for operation on nosuchdir: {systemError} (os error 2)\n", "hello", "nosuchdir");
    }

    private async Task AssertErrorAsync(string expectedError, params string[] arguments)
    {
        ProcessResult rg = await RipgrepComparer.AssertMatchesAsync(TestContext, 2, arguments);

        Assert.AreEqual(expectedError, Encoding.UTF8.GetString(rg.StandardError.Span));
    }
}
