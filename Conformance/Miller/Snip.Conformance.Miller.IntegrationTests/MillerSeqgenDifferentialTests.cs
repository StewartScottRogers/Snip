namespace Snip.Conformance.Miller;

/// <summary>Compares <c>seqgen</c> with the pinned mlr 6.24.0.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerSeqgenDifferentialTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("seqgen", "--help")]
    [DataRow("help", "verb", "seqgen")]
    [DataRow("seqgen")]
    [DataRow("seqgen", "--stop", "5")]
    [DataRow("seqgen", "-f", "n", "--start", "1", "--stop", "10", "--step", "3")]
    [DataRow("seqgen", "-f", "a,b", "--stop", "2", "then", "put", "$c=1")]
    [DataRow("seqgen", "--start", "5", "--stop", "-5", "--step", "-2")]
    [DataRow("seqgen", "--start", "0.1", "--stop", "0.5", "--step", "0.1")]
    [DataRow("seqgen", "--start", "5", "--stop", "1.5", "--step", "-0.75")]
    [DataRow("seqgen", "--start", "0x10", "--stop", "0x12")]
    [DataRow("-O", "seqgen", "--start", "010", "--stop", "012")]
    [DataRow("seqgen", "--start", "9223372036854775806", "--stop", "9223372036854775808", "--step", "3000")]
    [DataRow("seqgen", "--stop", "0")]
    [DataRow("seqgen", "--start", "1", "--stop", "1", "--step", "0")]
    [DataRow("--ojson", "seqgen", "--stop", "1200", "then", "tail", "-n", "2")]
    [DataRow("--ocsv", "seqgen", "--stop", "1200")]
    [DataRow("seqgen", "--stop", "2", "--", "nosuch.csv")]
    public async Task Run_Counters_MatchMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, arguments)).ExitCode);

    [TestMethod]
    [DataRow("seqgen", "--stop", "2", "then", "put", "$y=$i*2", "nosuch.csv")]
    [DataRow("--icsv", "--ojson", "cat", "then", "seqgen", "--stop", "2", "in.csv")]
    [DataRow("seqgen", "--stop", "3", "then", "put", "$n=NR.\":\".FNR.\":\".FILENAME.\":\".FILENUM; end{print NR.FILENAME.FILENUM.FNR}")]
    [DataRow("seqgen", "--stop", "0", "then", "put", "end{print NR.FILENAME.FILENUM.FNR}")]
    [DataRow("--icsv", "--ojson", "cat", "then", "seqgen", "--stop", "2", "then", "put", "$n=NR.FILENAME; end{print NR.FILENAME}", "in.csv")]
    public async Task Run_InAChain_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, arguments)).ExitCode);

    /// <summary>
    /// How far the counting goes once <c>head</c> is done, where mlr on one processor gives the same count in every run (ADR-0511, ADR-0576):
    /// right before what follows <c>head</c>, and with a stop too near for the news to matter before it.
    /// </summary>
    [TestMethod]
    [DoNotParallelize]
    [Timeout(120_000)]
    [DataRow("seqgen", "--stop", "9000000000000000000", "then", "head", "-n", "2")]
    [DataRow("seqgen", "--stop", "1000000000", "then", "head", "-n", "2", "then", "put", "end{print NR.\":\".FNR.\":\".FILENAME}")]
    [DataRow("seqgen", "--stop", "1000000000", "then", "head", "-n", "0", "then", "put", "end{print NR}")]
    [DataRow("seqgen", "--stop", "1000", "then", "put", "-q", "@c+=1;emit $*;end{print @c}", "then", "head", "-n", "1")]
    [DataRow("seqgen", "--stop", "1000", "then", "put", "-q", "tee > \"out\", $*;emit $*", "then", "head", "-n", "2", "then", "put", "end{print NR}")]
    [DataRow("seqgen", "--stop", "100000", "then", "tee", "out", "then", "head", "-n", "2")]
    public async Task Run_SeqgenAroundHead_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesMlrOnOneProcessorAsync(TestContext, new FixtureTreeBuilder().AddFile("unused", ""), arguments)).ExitCode);

    [TestMethod]
    [DataRow("seqgen", "--step", "0", "--stop", "5")]
    [DataRow("seqgen", "--start", "x")]
    [DataRow("seqgen", "--start", "010")]
    [DataRow("seqgen", "--stop", "")]
    [DataRow("seqgen", "--step", "NaN")]
    [DataRow("seqgen", "--start")]
    [DataRow("seqgen", "-f")]
    [DataRow("seqgen", "-q")]
    [DataRow("--icsv", "cat", "then", "seqgen", "--start", "x", "in.csv")]
    public async Task Run_BadFlag_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesAsync(TestContext, arguments)).ExitCode);
}
