namespace Snip.Conformance.Miller;

/// <summary>
/// Compares <c>snip data</c> with the pinned mlr 6.24.0 on every verb snip has ported: its help, and command lines
/// covering its main options (<see cref="MillerComparer" />).
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerVerbDifferentialTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("cat")]
    [DataRow("count")]
    [DataRow("count-distinct")]
    [DataRow("cut")]
    [DataRow("fill-down")]
    [DataRow("fill-empty")]
    [DataRow("filter")]
    [DataRow("having-fields")]
    [DataRow("head")]
    [DataRow("join")]
    [DataRow("label")]
    [DataRow("merge-fields")]
    [DataRow("nest")]
    [DataRow("nothing")]
    [DataRow("put")]
    [DataRow("rename")]
    [DataRow("reorder")]
    [DataRow("reshape")]
    [DataRow("sec2gmt")]
    [DataRow("sort")]
    [DataRow("stats1")]
    [DataRow("stats2")]
    [DataRow("step")]
    [DataRow("tail")]
    [DataRow("top")]
    [DataRow("uniq")]
    [DataRow("unsparsify")]
    public async Task Help_PrintsTheVerbsUsage_MatchesMlr(string verb) =>
        await AssertSucceedsAndMatchesAsync(verb, "--help");

    [TestMethod]
    [DataRow("cat", "-n", "-g", "color")]
    [DataRow("cat", "-N", "idx")]
    [DataRow("head", "-n", "1", "-g", "shape")]
    [DataRow("tail", "-n", "1", "-g", "color")]
    [DataRow("cut", "-o", "-f", "shape,color")]
    [DataRow("cut", "-x", "-r", "-f", "^[xy]$")]
    [DataRow("having-fields", "--at-least", "color")]
    [DataRow("having-fields", "--any-matching", "\"^SH\"i")]
    [DataRow("label", "c,s")]
    [DataRow("rename", "color,colour")]
    [DataRow("rename", "-g", "-r", "o(.),<\\1>")]
    [DataRow("reorder", "-f", "y,x")]
    [DataRow("reorder", "-e", "-f", "color,shape")]
    [DataRow("sort", "-f", "color", "-nr", "x")]
    [DataRow("sort", "-c", "shape", "-nf", "y")]
    [DataRow("uniq", "-g", "color,shape", "-c")]
    [DataRow("uniq", "-a", "-c")]
    [DataRow("uniq", "-a", "-n")]
    public async Task BasicVerb_OnShapes_MatchesMlr(params string[] verbAndArguments) =>
        await AssertOnFileMatchesAsync("shapes.csv", verbAndArguments);

    [TestMethod]
    [DataRow("count")]
    [DataRow("count", "-g", "color")]
    [DataRow("count", "-n", "-g", "shape")]
    [DataRow("count-distinct", "-f", "color,shape")]
    [DataRow("count-distinct", "-u", "-f", "color,shape")]
    [DataRow("stats1", "-a", "count,sum,mean,min,max,mode,antimode", "-f", "x,y", "-g", "color")]
    [DataRow("stats1", "-a", "var,stddev,meaneb,skewness,kurtosis", "-f", "y")]
    [DataRow("stats1", "-a", "p10,median,p90,minlen,maxlen,mad,distinct_count,null_count", "-f", "x,y")]
    [DataRow("stats1", "-i", "-a", "p25,p75", "-f", "y", "-g", "shape")]
    [DataRow("stats2", "-a", "linreg-ols,r2,cov,corr", "-f", "k,y")]
    [DataRow("stats2", "--fit", "-a", "linreg-ols", "-f", "k,y")]
    [DataRow("merge-fields", "-a", "min,max,sum", "-f", "x,y", "-o", "out")]
    [DataRow("merge-fields", "-k", "-c", "x,y", "-a", "count")]
    [DataRow("top", "-n", "2", "-f", "y", "-g", "color")]
    [DataRow("top", "-n", "1", "-f", "x", "-a")]
    [DataRow("top", "--min", "-f", "x,y", "-o", "best")]
    [DataRow("step", "-a", "delta,shift,shift_lag,shift_lead_2,from-first,ratio,rsum,rprod,counter", "-f", "y")]
    [DataRow("step", "-a", "ewma", "-d", "0.1,0.9", "-f", "y", "-g", "color")]
    [DataRow("step", "-a", "slwin_1_1", "-f", "y")]
    public async Task StatsVerb_OnShapes_MatchesMlr(params string[] verbAndArguments) =>
        await AssertOnFileMatchesAsync("shapes.csv", verbAndArguments);

    [TestMethod]
    [DataRow("gaps.csv", "fill-down", "-f", "a,b")]
    [DataRow("gaps.csv", "fill-down", "-a", "-f", "a,b")]
    [DataRow("gaps.csv", "fill-down", "--all")]
    [DataRow("gaps.csv", "fill-empty")]
    [DataRow("gaps.csv", "fill-empty", "-v", "0")]
    [DataRow("gaps.csv", "fill-empty", "-S", "-v", "0")]
    [DataRow("long.csv", "reshape", "-s", "key,value")]
    [DataRow("in.csv", "reshape", "-i", "a,b", "-o", "key,value")]
    [DataRow("shapes.csv", "reshape", "-r", "^[xy]$", "-o", "key,value")]
    [DataRow("packed.csv", "nest", "--ivar", ";", "-f", "v")]
    [DataRow("packed.csv", "nest", "--explode", "--values", "--across-records", "-f", "v", "--nested-fs", ";")]
    [DataRow("packed.csv", "nest", "--explode", "--values", "--across-fields", "-f", "v", "--nested-fs", "semicolon")]
    [DataRow("packed.csv", "nest", "--evar", ";", "-f", "v")]
    [DataRow("times.csv", "sec2gmt", "t")]
    [DataRow("times.csv", "sec2gmt", "-3", "t,u")]
    [DataRow("times.csv", "sec2gmt", "--millis", "t")]
    public async Task ReshapeVerb_OnItsFile_MatchesMlr(string file, params string[] verbAndArguments) =>
        await AssertOnFileMatchesAsync(file, verbAndArguments);

    [TestMethod]
    [DataRow("unsparsify")]
    [DataRow("unsparsify", "--fill-with", "X")]
    [DataRow("unsparsify", "-f", "z,a")]
    public async Task Unsparsify_FillsMissingKeys_MatchesMlr(params string[] verbAndArguments) =>
        await AssertSucceedsAndMatchesAsync(["--ijsonl", "--ojson", .. verbAndArguments, "sparse.jsonl"]);

    [TestMethod]
    [DataRow("-j", "color")]
    [DataRow("--np", "--ul", "--ur", "-j", "color")]
    [DataRow("--ul", "--ur", "-j", "color")]
    [DataRow("--lp", "left_", "--rp", "right_", "-j", "color")]
    [DataRow("-u", "-j", "color")]
    [DataRow("-s", "-j", "color")]
    [DataRow("-l", "color", "-r", "shape", "-j", "both")]
    public async Task Join_PairsColorsWithShapes_MatchesMlr(params string[] options) =>
        await AssertOnFileMatchesAsync("shapes.csv", ["join", .. options, "-f", "colors.csv"]);

    [TestMethod]
    [DataRow("nothing")]
    [DataRow("put", "$z = $x . \"_\" . $y; unset $k")]
    [DataRow("put", "-q", "@sum[$color][$shape] += $y; end { emit @sum, \"color\", \"shape\" }")]
    [DataRow("put", "-q", "@sum[$color][$shape] += $y; end { emitp @sum, \"color\" }")]
    [DataRow("put", "-S", "$t = typeof($x) . \":\" . asserting_not_null($color)")]
    [DataRow("put", "func f(n) { return n <= 1 ? 1 : n * f(n-1) } $f = f($k)")]
    [DataRow("put", "$* = mapexcept($*, \"x\"); $s = splitax(\"a,b\", \",\")")]
    [DataRow("put", "-s", "n=3", "$n = @n + NR")]
    [DataRow("put", "-v", "$z = 1 + 2 * 3")]
    [DataRow("put", "filter $k > 2")]
    [DataRow("filter", "$color == \"red\" && $y > 9")]
    [DataRow("filter", "-x", "is_empty($x)")]
    [DataRow("filter", "$shape =~ \"^s(.*)e$\"")]
    [DataRow("filter", "-q", "true")]
    public async Task DslVerbOrNothing_OnShapes_MatchesMlr(params string[] verbAndArguments) =>
        await AssertOnFileMatchesAsync("shapes.csv", verbAndArguments);

    [TestMethod]
    [DataRow("count", "-d", "-g", "shape")]
    [DataRow("cut", "color")]
    [DataRow("fill-down")]
    [DataRow("having-fields", "--all-defined", "x,y")]
    [DataRow("join", "-j", "color")]
    [DataRow("join", "-j", "color", "-f", "missing.csv")]
    [DataRow("label", "c,c")]
    [DataRow("nest", "--ivar", ";")]
    [DataRow("reshape", "-i", "x")]
    [DataRow("sort")]
    [DataRow("stats1", "-a", "nosuch", "-f", "x")]
    [DataRow("stats1", "-a", "sum")]
    [DataRow("stats2", "-a", "cov", "-f", "x")]
    [DataRow("step", "-a", "nosuch", "-f", "x")]
    [DataRow("top", "-n", "x", "-f", "y")]
    [DataRow("uniq")]
    public async Task Verb_GivenWrongArguments_ExitsOneWithTheMessage_MatchesMlr(params string[] verbAndArguments) =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesAsync(TestContext, ["--icsv", "--ojson", .. verbAndArguments, "shapes.csv"])).ExitCode);

    [TestMethod]
    [DataRow("--ojson")]
    [DataRow("--ojsonl")]
    [DataRow("--ocsv")]
    [DataRow("--otsv")]
    [DataRow("--oxtab")]
    [DataRow("--opprint")]
    [DataRow("--opprint", "--barred")]
    [DataRow("--opprint", "--right")]
    [DataRow("--omd")]
    [DataRow("--onidx")]
    [DataRow("--odkvp")]
    public async Task OutputFormat_WritesStandardInputsRecords_MatchesMlr(params string[] flags) =>
        await MillerComparer.AssertMatchesWithInputAsync(TestContext, "a,b\n1,\"x y\"\n,\"q\"\"r\"\nz\u00e9,3.50\n", ["--icsv", .. flags, "cat"]);

    private Task AssertOnFileMatchesAsync(string file, string[] verbAndArguments) =>
        AssertSucceedsAndMatchesAsync(["--icsv", "--ojson", .. verbAndArguments, file]);

    // Exit 0 as well as a match, so a mistyped case in which both programs fail alike does not pass.
    private async Task AssertSucceedsAndMatchesAsync(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, arguments)).ExitCode);
}
