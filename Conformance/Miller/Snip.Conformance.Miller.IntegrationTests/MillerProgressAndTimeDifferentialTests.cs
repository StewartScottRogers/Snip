using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Conformance.Miller;

/// <summary>
/// <c>--nr-progress-mod</c>, <c>--time</c>, <c>--load</c>, <c>--mload</c> and <c>--no-auto-unsparsify</c> in <c>snip data</c> and the pinned mlr.
/// <c>--time</c>'s line holds the seconds taken and each program's own name, so those two are taken out before the outputs are compared.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed partial class MillerProgressAndTimeDifferentialTests
{
    /// <summary>The test's context, set by MSTest.</summary>
    public required TestContext TestContext { get; set; }

    /// <summary>Progress lines, and the flags that change nothing.</summary>
    /// <param name="arguments">The arguments.</param>
    [TestMethod]
    [DataRow(new[] { "--icsv", "--ocsv", "--nr-progress-mod", "1", "cat", "in.csv", "gaps.csv" }, DisplayName = "progress over two files")]
    [DataRow(new[] { "--icsv", "--ocsv", "--nr-progress-mod", "2", "head", "-n", "1", "in.csv", "in.csv" }, DisplayName = "progress past head")]
    [DataRow(new[] { "--icsv", "--ocsv", "--nr-progress-mod", "1", "put", "-q", "eprint NR", "in.csv" }, DisplayName = "progress before the first verb")]
    [DataRow(new[] { "--icsv", "--ocsv", "--nr-progress-mod", "1", "join", "-j", "a", "-f", "in.csv", "in.csv" }, DisplayName = "progress not of join's left file")]
    [DataRow(new[] { "--icsv", "--ocsv", "--nr-progress-mod", "2", "-I", "cat", "in.csv", "gaps.csv" }, DisplayName = "progress with -I")]
    [DataRow(new[] { "--nr-progress-mod", "1", "--igen", "--gen-stop", "3", "cat" }, DisplayName = "progress of generated records")]
    [DataRow(new[] { "--nr-progress-mod", "1", "seqgen", "--stop", "3", "in.csv" }, DisplayName = "no progress for seqgen")]
    [DataRow(new[] { "--nr-progress-mod", "1", "-n", "put", "end{}" }, DisplayName = "no progress with -n")]
    [DataRow(new[] { "--nr-progress-mod", "0", "cat", "in.csv" }, DisplayName = "progress of zero")]
    [DataRow(new[] { "--load", "nosuch.mlr", "--icsv", "--ocsv", "cat", "in.csv" }, DisplayName = "--load")]
    [DataRow(new[] { "--mload", "command.mlr", "nosuch.mlr", "--", "--icsv", "--ocsv", "cat", "in.csv" }, DisplayName = "--mload")]
    [DataRow(new[] { "--load" }, DisplayName = "--load without a file")]
    [DataRow(new[] { "--no-auto-unsparsify", "--ijson", "--ocsv", "cat", "sparse.jsonl" }, DisplayName = "--no-auto-unsparsify to CSV")]
    [DataRow(new[] { "--no-auto-unsparsify", "--ijson", "--opprint", "cat", "sparse.jsonl" }, DisplayName = "--no-auto-unsparsify to PPRINT")]
    [DataRow(new[] { "--no-auto-unsparsify", "--ijson", "--oxtab", "cat", "sparse.jsonl" }, DisplayName = "--no-auto-unsparsify to XTAB")]
    public Task Run_Flag_MatchesMlr(string[] arguments) => MillerComparer.AssertMatchesWithWrittenFilesAsync(this.TestContext, arguments);

    /// <summary><c>--time</c>'s line, or none.</summary>
    /// <param name="arguments">The arguments.</param>
    [TestMethod]
    [DataRow(new[] { "--time", "--icsv", "--ocsv", "put", "$c = 1", "in.csv" }, DisplayName = "an argument with a space")]
    [DataRow(new[] { "--time", "-n", "put", "-q", "end{}", "a\tb", "it's here", "q\"uo te" }, DisplayName = "a tab and quotes")]
    [DataRow(new[] { "--time", "-n", "sort", "-nr", "x" }, DisplayName = "a verb's short flags as typed")]
    [DataRow(new[] { "--time", "--nr-progress-mod", "1", "--icsv", "--ocsv", "cat", "in.csv" }, DisplayName = "after the progress")]
    [DataRow(new[] { "--time", "-I", "--icsv", "--ocsv", "cat", "in.csv", "gaps.csv" }, DisplayName = "once with -I")]
    [DataRow(new[] { "--time", "-n", "put", "-X", "end{}" }, DisplayName = "no records run")]
    [DataRow(new[] { "--time", "--icsv", "cat", "in.csv", "nosuch.csv" }, DisplayName = "an input that does not open")]
    [DataRow(new[] { "--time", "--version" }, DisplayName = "version")]
    [DataRow(new[] { "-s", "time.args", "cat" }, DisplayName = "-s prints the command line as typed")]
    public async Task Run_Time_MatchesMlrButForTheSecondsAndTheProgramName(string[] arguments)
    {
        DifferentialOutcome outcome = await MillerComparer.RunBothAsync(this.TestContext, arguments);
        ProcessResult mlr = outcome.Upstream;
        ProcessResult snip = outcome.Snip;

        Assert.AreEqual(mlr.ExitCode, snip.ExitCode);
        Assert.AreEqual(Encoding.UTF8.GetString(mlr.StandardOutput.Span), Encoding.UTF8.GetString(snip.StandardOutput.Span));
        Assert.AreEqual(WithoutSecondsAndProgramName(mlr.StandardError), WithoutSecondsAndProgramName(snip.StandardError));
    }

    private static string WithoutSecondsAndProgramName(ReadOnlyMemory<byte> standardError) =>
        TimeLineStart().Replace(Encoding.UTF8.GetString(standardError.Span), "TIME PROGRAM ");

    [GeneratedRegex(@"^[0-9]+\.[0-9]{6} (snip data|'[^'\n]*mlr(\.exe)?'|[^ '\n]*mlr(\.exe)?) ", RegexOptions.Multiline)]
    private static partial Regex TimeLineStart();
}
