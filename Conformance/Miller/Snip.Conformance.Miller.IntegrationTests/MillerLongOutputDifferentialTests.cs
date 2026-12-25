using System.Text;

namespace Snip.Conformance.Miller;

/// <summary>
/// Compares runs whose output is many of the pieces <c>snip data</c> holds and writes it in (ADR-0446) with the pinned mlr 6.24.0: the order of records and
/// printed text, what is lost and what is kept when an error ends the run in the middle, and characters that a piece ends in.
/// </summary>
/// <remarks>
/// No case fails after its first batch of 500 records: how much of the batches before it mlr has written by then varies from run to run (measured).
/// </remarks>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerLongOutputDifferentialTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("--ojson", "repeat", "-n", "3000", "then", "put", "print \"p\".$a", DisplayName = "records and printed text")]
    [DataRow("--ojson", "repeat", "-n", "3000", "then", "put", "-q", "print $a; emit mapsum($*,{\"c\":1})", DisplayName = "emitted records and printed text")]
    [DataRow("--ojson", "repeat", "-n", "3000", "then", "put", "end{for(i=0;i<9000;i+=1){print i}}", DisplayName = "end block")]
    [DataRow("--ocsv", "repeat", "-n", "9000", "then", "head", "-n", "7000", DisplayName = "head ends early")]
    [DataRow("--opprint", "repeat", "-n", "5000", "then", "tac", DisplayName = "table laid out at the end")]
    [DataRow("--opprint", "--barred", "repeat", "-n", "5000", DisplayName = "barred table")]
    [DataRow("--oyaml", "repeat", "-n", "5000", DisplayName = "YAML list")]
    [DataRow("--oxtab", "repeat", "-n", "5000", DisplayName = "XTAB")]
    public async Task Run_LongOutput_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, ["--icsv", .. arguments, "in.csv"])).ExitCode);

    [TestMethod]
    [DataRow(false, "repeat", "-n", "9000", "then", "put", "if (NR==2) {$c=asserting_int(\"q\")}", DisplayName = "assertion loses the batch")]
    [DataRow(false, "repeat", "-n", "9000", "then", "tac", "then", "put", "if ($a==1) {$c=asserting_int(\"q\")}", DisplayName = "assertion at the end of the stream loses the batch")]
    [DataRow(false, "repeat", "-n", "9000", "then", "put", "print $a; end{x=asserting_int(\"q\")}", DisplayName = "assertion in an end block loses the batch")]
    [DataRow(true, "repeat", "-n", "9000", "then", "put", "print $a; if (NR==2) {int x=\"a\"}", DisplayName = "type error keeps what came before")]
    [DataRow(true, "repeat", "-n", "9000", "then", "put", "end{for(i=0;i<9000;i+=1){print i} int x=\"a\"}", DisplayName = "type error in an end block keeps what came before")]
    public async Task Run_ErrorAfterLongOutput_KeepsWhatMlrKeeps(bool keeps, params string[] verbs)
    {
        ProcessResult result = await MillerComparer.AssertMatchesAsync(TestContext, ["--icsv", "--ojson", .. verbs, "in.csv"]);

        Assert.AreEqual(1, result.ExitCode);
        Assert.AreEqual(keeps, !result.StandardOutput.IsEmpty);
    }

    /// <summary>Records of different lengths, each repeated for several pieces, so that pieces end in many places in a character or beside a byte that is not UTF-8.</summary>
    [TestMethod]
    [DataRow("--ojson")]
    [DataRow("--ocsv")]
    [DataRow("--oxtab")]
    [DataRow("--opprint")]
    public async Task Run_LongOutputOfCharactersAndBytes_MatchesMlr(string format)
    {
        byte[] lines = [.. "a\n"u8, .. "\U0001f600xy\n"u8, .. "\u20ac\u00ffz"u8, 0xFF, 0x80, (byte)'\n', 0xF0, 0x9F, .. "\U0001f600\u00e9q\n"u8];
        FixtureTreeBuilder files = new FixtureTreeBuilder().AddFile("bytes.csv", lines);

        ProcessResult result = await MillerComparer.AssertMatchesOnFilesAsync(TestContext, files, [], "--icsv", format, "repeat", "-n", "20000", "bytes.csv");

        Assert.AreEqual(0, result.ExitCode, Encoding.UTF8.GetString(result.StandardError.Span));
    }
}
