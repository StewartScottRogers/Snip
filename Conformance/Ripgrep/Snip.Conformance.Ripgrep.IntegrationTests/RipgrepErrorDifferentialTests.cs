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
    [DataRow("[", "data")]
    [DataRow("a{2,1}", "data")]
    [DataRow("(?z)", "data")]
    [DataRow("\\p{Nope}", "data")]
    [DataRow("(?=x)", "data")]
    [DataRow("-P", "(", "data")]
    [DataRow("a\\nb", "data")]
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
