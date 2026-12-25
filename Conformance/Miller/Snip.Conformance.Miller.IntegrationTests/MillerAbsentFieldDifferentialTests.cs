namespace Snip.Conformance.Miller;

/// <summary>
/// Compares an absent value in the output with the pinned mlr 6.24.0. Where a <c>tee</c>, <c>split</c> or JSON redirect fails on such a record,
/// mlr ends differently from run to run, or in Go's deadlock panic (ADR-0255), so unit tests pin those.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerAbsentFieldDifferentialTests
{
    private const string FourRecords = "a=1\na=2\na=3\na=4\n";
    private const string AbsentAtThird = "NR==3{$c=[$a,$nosuch]}";

    private static readonly string[] Records =
        ["{\"x\":[1,2]}", "{\"x\":{\"b\":3}}", "{\"x\":[]}", "{\"x\":{}}", "{\"x\":5}", "{\"x\":null}", "{\"x\":true}", "{\"x\":\"abc\"}"];

    public TestContext TestContext { get; set; } = null!;

    /// <summary>The interpolated percentiles of <c>stats1</c> and <c>bootstrap-ci</c>, on each record alone and on all of them.</summary>
    [TestMethod]
    [DataRow("--odkvp")]
    [DataRow("--oxtab")]
    [DataRow("--ocsv")]
    [DataRow("--ojson")]
    [DataRow("--ojsonl")]
    [DataRow("--otsv")]
    [DataRow("--onidx")]
    [DataRow("--opprint")]
    [DataRow("--omd")]
    [DataRow("--oyaml")]
    public async Task Run_InterpolatedPercentile_MatchesMlr(string format)
    {
        foreach (string input in Records.Append(string.Join('\n', Records)))
        {
            await MillerComparer.AssertMatchesWithInputAsync(this.TestContext, input + "\n", "--ijson", format, "stats1", "-i", "-a", "p50", "-f", "x");
            await MillerComparer.AssertMatchesWithInputAsync(this.TestContext, input + "\n", "--ijson", format, "--seed", "1", "bootstrap-ci", "-i", "-f", "x", "-n", "20", "-a", "p50");
        }
    }

    [TestMethod]
    [DataRow("--odkvp")]
    [DataRow("--oxtab")]
    [DataRow("--oxtab", "--xvright")]
    [DataRow("--ocsv")]
    [DataRow("--ocsv", "--quote-all")]
    [DataRow("--ocsvlite")]
    [DataRow("--otsv")]
    [DataRow("--onidx")]
    [DataRow("--opprint")]
    [DataRow("--opprint", "--barred")]
    [DataRow("--opprint", "--right")]
    [DataRow("--omd")]
    [DataRow("--oyaml")]
    [DataRow("--ojson")]
    [DataRow("--ojson", "--no-jvstack")]
    [DataRow("--ojson", "--no-jlistwrap")]
    [DataRow("--ojson", "--jvquoteall")]
    [DataRow("--ojson", "-C")]
    [DataRow("--ojsonl")]
    [DataRow("--ojsonl", "--jlistwrap")]
    public async Task Run_AbsentInAnArray_MatchesMlr(params string[] format)
    {
        await MillerComparer.AssertMatchesWithInputAsync(this.TestContext, FourRecords, [.. format, "put", AbsentAtThird]);
        await MillerComparer.AssertMatchesWithInputAsync(this.TestContext, FourRecords, [.. format, "--no-auto-flatten", "put", AbsentAtThird]);
        await MillerComparer.AssertMatchesWithInputAsync(this.TestContext, FourRecords, [.. format, "put", "$c={\"d\":[{\"e\":$nosuch,\"f\":[$nosuch]}]}"]);
    }

    [TestMethod]
    [DataRow("json-stringify")]
    [DataRow("json-stringify", "--jvstack")]
    [DataRow("json-parse")]
    [DataRow("flatten")]
    [DataRow("sparsify")]
    [DataRow("sort", "-f", "c")]
    [DataRow("count-distinct", "-f", "c")]
    [DataRow("uniq", "-g", "c")]
    [DataRow("uniq", "-a")]
    [DataRow("uniq", "-a", "-c")]
    [DataRow("nest", "--evar", ";", "-f", "c")]
    [DataRow("stats1", "-a", "minlen,mode,count,distinct_count", "-f", "c")]
    [DataRow("clean-whitespace")]
    [DataRow("grep", "q")]
    [DataRow("cut", "-x", "-f", "c")]
    [DataRow("put", "$d=string($c)")]
    [DataRow("put", "$d=format(\"{}\",$c)")]
    [DataRow("put", "$d=substr($c,0,1)")]
    [DataRow("put", "$d=clean_whitespace($c)")]
    [DataRow("put", "$d=splitax($c,\",\")")]
    [DataRow("put", "$d=mode([$c,1])")]
    [DataRow("put", "$d=mode($c)")]
    [DataRow("put", "$d=distinct_count($c)")]
    [DataRow("put", "$d=json_stringify($c);unset $c")]
    [DataRow("put", "print NR")]
    public async Task Run_VerbAfterIt_MatchesMlr(params string[] verb)
    {
        foreach (string format in new[] { "--ojson", "--oxtab" })
        {
            await MillerComparer.AssertMatchesWithInputAsync(this.TestContext, FourRecords, [format, "put", "$c=[$a,$nosuch]", "then", .. verb]);
        }
    }

    /// <summary>A field that is an absent itself, which only a verb can make.</summary>
    [TestMethod]
    [DataRow("json-stringify")]
    [DataRow("sparsify")]
    [DataRow("stats1", "-a", "count,mode,minlen,distinct_count", "-f", "x_p50")]
    [DataRow("count-distinct", "-f", "x_p50")]
    [DataRow("sort", "-f", "x_p50")]
    [DataRow("altkv")]
    [DataRow("uniq", "-a")]
    [DataRow("nest", "--evar", ";", "-f", "x_p50")]
    [DataRow("grep", "absent")]
    [DataRow("put", "$z=$x_p50.\"a\";$w=string($x_p50);print $x_p50")]
    public async Task Run_VerbAfterAnAbsentField_MatchesMlr(params string[] verb) =>
        await MillerComparer.AssertMatchesWithInputAsync(this.TestContext, "{\"x\":[1,2]}\n", ["--ijson", "--oxtab", "stats1", "-i", "-a", "p50", "-f", "x", "then", .. verb]);

    /// <summary>The files too are left as mlr leaves them: whole, or empty where a map or array has no text.</summary>
    [TestMethod]
    [DataRow("-n", "--oxtab", "put", "-q", "end{emit > \"f1\", {\"c\":[1,@n]}}")]
    [DataRow("--icsv", "--oxtab", "put", "$c=[1,$nosuch]", "then", "tee", "f1", "in.csv")]
    [DataRow("--icsv", "--oxtab", "put", "-q", "$c=[1,$nosuch];tee > \"f1\", $*", "in.csv")]
    [DataRow("--icsv", "--ocsv", "put", "$c=[1,$nosuch]", "then", "split", "-n", "1", "--prefix", "f", "in.csv")]
    [DataRow("--icsv", "--ojson", "put", "$c=[1,$nosuch];dump > \"f1\", $*", "in.csv")]
    public async Task Run_FilesOfTheRun_MatchMlr(params string[] arguments) =>
        await MillerComparer.AssertMatchesWithWrittenFilesAsync(this.TestContext, arguments);
}
