namespace Snip.Conformance.Miller;

/// <summary>
/// Compares <c>snip data</c> with the pinned mlr 6.24.0 on three behaviours Snippy reported as faults: <c>--seed</c>
/// given to <c>put</c>, <c>typeof</c> of a JSON null and a <c>--files</c> list with CRLF line endings. mlr does the
/// same in all three, so snip keeps them (<see cref="MillerComparer" />).
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerSnippyReportDifferentialTests
{
    public TestContext TestContext { get; set; } = null!;

    /// <summary>
    /// <c>--seed</c> after <c>put</c> or <c>filter</c> is read as a main flag and changes no draw: the numbers stay
    /// those of the main <c>--seed</c>, and without one they differ from run to run, so no case compares them.
    /// </summary>
    [TestMethod]
    [DataRow("-n", "--seed", "7", "put", "--seed", "1", "end{print urand()}")]
    [DataRow("-n", "--seed", "7", "filter", "--seed", "1", "true;end{print urand()}")]
    [DataRow("-n", "put", "--seed", "7", "end{print typeof(urand())}")]
    [DataRow("-n", "put", "--seed", "abc", "end{print 1}")]
    [DataRow("-n", "put", "--seed", "end{print 1}")]
    [DataRow("-n", "put", "--seed")]
    public async Task Run_SeedAfterTheVerb_MatchesMlr(params string[] arguments) =>
        await MillerComparer.AssertMatchesAsync(this.TestContext, arguments);

    [TestMethod]
    [DataRow("$t=typeof($a);$s=asserting_null($a)")]
    [DataRow("$e=is_empty($a);$ne=is_not_empty($a);$nn=is_not_null($a);$n=is_null($a);$s=is_string($a)")]
    [DataRow("$t=typeof($a);$w=asserting_not_empty($a)")]
    public async Task Run_TypeOfAJsonNull_MatchesMlr(string expression)
    {
        foreach (string format in new[] { "--ojson", "--ocsv" })
        {
            await MillerComparer.AssertMatchesWithInputAsync(this.TestContext, "{\"a\":null}\n", "--ijson", format, "put", expression);
        }
    }

    /// <summary>
    /// A carriage return before a newline stays part of the file name, and a last line with no newline is not read. Of two files that do not open, mlr on
    /// one processor names the last in every run; on more it now and then names the first (ADR-0576).
    /// </summary>
    [TestMethod]
    [DoNotParallelize]
    [DataRow("a.dkvp\nb.dkvp\n")]
    [DataRow("a.dkvp\r\nb.dkvp\r\n")]
    [DataRow("a.dkvp\nb.dkvp\r\n")]
    [DataRow("a.dkvp\r\nb.dkvp")]
    [DataRow("a.dkvp\nb.dkvp")]
    public async Task Run_FilesList_MatchesMlr(string list)
    {
        FixtureTreeBuilder files = new FixtureTreeBuilder()
            .AddFile("a.dkvp", "x=1\n")
            .AddFile("b.dkvp", "x=2\n")
            .AddFile("list.txt", list);

        await MillerComparer.AssertMatchesMlrOnOneProcessorAsync(this.TestContext, files, "--files", "list.txt", "cat");
    }
}
