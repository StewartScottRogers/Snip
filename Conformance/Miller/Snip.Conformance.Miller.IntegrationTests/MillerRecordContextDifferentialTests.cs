namespace Snip.Conformance.Miller;

/// <summary>
/// Compares <c>NR</c>, <c>FNR</c>, <c>FILENAME</c> and <c>FILENUM</c> as the verb after another one sees them with the pinned mlr 6.24.0, over two
/// input files: a record that a verb held keeps the context it was read with (ADR-0240).
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerRecordContextDifferentialTests
{
    private const string PutContext = "$context=NR.\":\".FNR.\":\".FILENAME.\":\".FILENUM";

    private const string PrintContextAtEnd = "end{emit {\"end\":NR.\":\".FNR.\":\".FILENAME.\":\".FILENUM}}";

    private static readonly FixtureTreeBuilder Files = new FixtureTreeBuilder()
        .AddFile("one.dkvp", "k=a,x=3,y=1\nk=b,x=1,y=4\nk=a,x=2,y=2\nk=b,x=2,y=9\n")
        .AddFile("two.dkvp", "k=a,x=5,y=3\nz=7\nk=b,x=1,y=4\nk=a,x=2,y=2\n")
        .AddFile("short.dkvp", "k=a,x=1\nk=b,x=1\nk=b,x=2\n")
        .AddFile("left.dkvp", "k=a,l=1\nk=c,l=2\nl=4\nk=d,l=3\n");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [Timeout(120_000)]
    [DataRow("sort", "-nr", "x")]
    [DataRow("sort", "-b", "-f", "k")]
    [DataRow("sort", "-f", "k", "-nr", "x")]
    [DataRow("tac")]
    [DataRow("tail", "-n", "1", "-g", "k")]
    [DataRow("tail", "-n", "3")]
    [DataRow("tail", "-n", "+3")]
    [DataRow("head", "-n", "1", "-g", "k")]
    [DataRow("head", "-n", "-2")]
    [DataRow("head", "-n", "-1", "-g", "k")]
    [DataRow("uniq", "-a")]
    [DataRow("uniq", "-a", "-c")]
    [DataRow("uniq", "-a", "-n")]
    [DataRow("uniq", "-g", "k")]
    [DataRow("uniq", "-g", "k", "-c")]
    [DataRow("uniq", "-g", "k", "-n")]
    [DataRow("uniq", "-d", "-g", "k")]
    [DataRow("uniq", "-u", "-g", "k")]
    [DataRow("top", "-f", "x", "-g", "k")]
    [DataRow("top", "-f", "x", "-g", "k", "-a")]
    [DataRow("top", "-n", "3", "--min", "-f", "x", "-a")]
    [DataRow("unsparsify")]
    [DataRow("unsparsify", "--fill-with", "X")]
    [DataRow("unsparsify", "-f", "q")]
    [DataRow("step", "-a", "shift", "-f", "x")]
    [DataRow("step", "-a", "shift_lead", "-f", "x")]
    [DataRow("step", "-a", "shift_lead,shift_lag,ratio,counter", "-f", "x,y", "-g", "k")]
    [DataRow("step", "-a", "ewma", "-d", "0.1,0.9", "-f", "x")]
    [DataRow("step", "-a", "slwin_1_1", "-f", "x")]
    [DataRow("step", "-a", "slwin_0_2,shift_lead", "-f", "x", "-g", "k")]
    [DataRow("fill-down", "-f", "z")]
    [DataRow("fill-down", "-a", "-f", "z")]
    [DataRow("fill-down", "--all")]
    [DataRow("count")]
    [DataRow("count", "-g", "k")]
    [DataRow("count", "-d", "-g", "k")]
    [DataRow("count-distinct", "-f", "k")]
    [DataRow("count-similar", "-g", "k")]
    [DataRow("stats1", "-a", "mean", "-f", "x", "-g", "k")]
    [DataRow("stats2", "-a", "linreg-ols,r2", "-f", "x,y", "-g", "k")]
    [DataRow("stats2", "-a", "linreg-ols", "--fit", "-f", "x,y", "-g", "k")]
    [DataRow("stats2", "-s", "-a", "cov", "-f", "x,y")]
    [DataRow("merge-fields", "-a", "sum", "-f", "x,y", "-o", "o")]
    [DataRow("nest", "--ivar", ";", "-f", "y")]
    [DataRow("reshape", "-s", "k,x")]
    [DataRow("reshape", "-i", "x,y", "-o", "n,v")]
    [DataRow("join", "-f", "left.dkvp", "-j", "k")]
    [DataRow("join", "--ul", "--ur", "-f", "left.dkvp", "-j", "k")]
    [DataRow("join", "--np", "--ul", "-f", "left.dkvp", "-j", "k")]
    [DataRow("join", "-s", "-f", "left.dkvp", "-j", "k")]
    [DataRow("join", "-s", "--ul", "--ur", "-f", "left.dkvp", "-j", "k")]
    [DataRow("join", "-s", "--np", "--ul", "-f", "left.dkvp", "-j", "k")]
    [DataRow("case", "-u", "-k", "-f", "k")]
    [DataRow("sec2gmt", "x")]
    [DataRow("tee", "copy")]
    [DataRow("nothing")]
    public Task Run_PutAfterVerb_SeesMlrsContext(params string[] verb) =>
        this.AssertMatchesAsync([.. verb, "then", "put", PutContext, "then", "put", PrintContextAtEnd, "one.dkvp", "two.dkvp"]);

    [TestMethod]
    [Timeout(120_000)]
    [DataRow("sort", "-nr", "x", "then", "tail", "-n", "2")]
    [DataRow("tac", "then", "sort", "-f", "k")]
    [DataRow("sort", "-nr", "x", "then", "uniq", "-a", "-c")]
    [DataRow("sort", "-f", "k", "then", "step", "-a", "shift_lead", "-f", "x")]
    [DataRow("step", "-a", "shift_lead", "-f", "x", "then", "unsparsify")]
    [DataRow("unsparsify", "then", "top", "-f", "x", "-g", "k", "-a")]
    [DataRow("join", "--ul", "--ur", "-f", "left.dkvp", "-j", "k", "then", "tac")]
    [DataRow("sort", "-nr", "x", "then", "head", "-n", "2")]
    [DataRow("sort", "-nr", "x", "then", "gap", "-n", "2")]
    [DataRow("sort", "-nr", "x", "then", "put", "-q", "@s[NR]=$*;end{emit @s,\"NR\"}")]
    public Task Run_PutAfterTwoVerbs_SeesMlrsContext(params string[] verbs) =>
        this.AssertMatchesAsync([.. verbs, "then", "put", PutContext, "one.dkvp", "two.dkvp"]);

    /// <summary>A group with fewer records than <c>step</c> looks forward: each record that comes out does so on the turn of a later one.</summary>
    [TestMethod]
    [Timeout(120_000)]
    [DataRow("slwin_0_2")]
    [DataRow("slwin_0_3")]
    public Task Run_PutAfterStepOnShortGroups_SeesMlrsContext(string stepper) =>
        this.AssertMatchesAsync("step", "-a", stepper, "-f", "x", "-g", "k", "then", "put", PutContext, "short.dkvp");

    [TestMethod]
    [Timeout(120_000)]
    [DataRow("sort", "-nr", "x")]
    [DataRow("uniq", "-a", "-c")]
    [DataRow("join", "--np", "--ul", "-f", "left.dkvp", "-j", "k")]
    public Task Run_NoInput_SeesMlrsContext(params string[] verb) =>
        this.AssertMatchesAsync(["-n", .. verb, "then", "put", PutContext, "then", "put", PrintContextAtEnd]);

    private Task<ProcessResult> AssertMatchesAsync(params string[] arguments) =>
        MillerComparer.AssertMatchesWithWrittenFilesAsync(this.TestContext, Files, new ChildProcessRunner(), arguments);
}
