using System.Text;

namespace Snip.Conformance.Miller;

/// <summary>
/// Compares <c>snip data</c> with the pinned mlr 6.24.0 on every row of the Runs and Errors tables in
/// Documentation/Product/Upstreams/Miller.md (<see cref="MillerComparer" />).
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerRunsAndErrorsDifferentialTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("--icsv", "--ojson", "cat", "in.csv")]
    [DataRow("--icsv", "cat", "in.csv")]
    [DataRow("--icsv", "--opprint", "head", "-n", "1", "then", "put", "$c=$a+$b", "in.csv")]
    [DataRow("--c2p", "cat", "in.csv")]
    [DataRow("--icsv", "--ojson", "filter", "$a==99", "in.csv")]
    [DataRow("--icsv", "filter", "-x", "$a==1", "in.csv")]
    [DataRow("--icsv", "nothing", "in.csv")]
    [DataRow("--icsv", "put", "stop", "in.csv")]
    [DataRow("-n", "put", "end{print 1/0}")]
    [DataRow("--icsv", "--ifs", ";", "--ojson", "cat", "in.csv")]
    public async Task Run_WritesRecords_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, arguments)).ExitCode);

    [TestMethod]
    [DataRow("--version")]
    [DataRow("--help")]
    [DataRow("-l")]
    [DataRow("help", "verb", "head")]
    public async Task Information_PrintsVersionOrHelp_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, arguments)).ExitCode);

    [TestMethod]
    public async Task NoArguments_PrintsUsageOnStandardError_MatchesMlr() =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesAsync(TestContext)).ExitCode);

    [TestMethod]
    [DataRow("--icsv", "--ojson", "nosuchverb", "in.csv")]
    [DataRow("--icsv", "--ojson", "cat", "then", "nosuch", "in.csv")]
    [DataRow("--c2p", "in.csv")]
    [DataRow("--icsv", "head", "-n", "1", "then")]
    [DataRow("--nosuchflag", "cat", "in.csv")]
    [DataRow("--icsv", "sort", "-q", "a", "in.csv")]
    [DataRow("--icsv", "head", "-n", "in.csv")]
    [DataRow("--icsv", "put", "$x=", "in.csv")]
    [DataRow("-n", "put", "end{emit nosuch(1)}")]
    [DataRow("-n", "put", "end{print asserting_int(\"x\")}")]
    [DataRow("--icsv", "cat", "rag.csv")]
    [DataRow("--ijson", "cat", "in.csv")]
    public async Task Error_WritesTheMessageAndExitsOne_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesAsync(TestContext, arguments)).ExitCode);

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public async Task MissingFile_GivesWindowsErrorText_MatchesMlr() =>
        await AssertMissingFileMatchesAsync("mlr: open missing.csv: The system cannot find the file specified.\n");

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public async Task MissingFile_GivesUnixErrorText_MatchesMlr() =>
        await AssertMissingFileMatchesAsync("mlr: open missing.csv: no such file or directory\n");

    private async Task AssertMissingFileMatchesAsync(string expectedError)
    {
        ProcessResult mlr = await MillerComparer.AssertMatchesAsync(TestContext, "--icsv", "cat", "missing.csv");

        Assert.AreEqual(1, mlr.ExitCode);
        Assert.AreEqual(expectedError, Encoding.UTF8.GetString(mlr.StandardError.Span));
    }
}
