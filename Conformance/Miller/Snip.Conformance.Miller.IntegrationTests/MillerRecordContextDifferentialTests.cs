namespace Snip.Conformance.Miller;

/// <summary>
/// Compares <c>NR</c>, <c>FNR</c>, <c>FILENAME</c> and <c>FILENUM</c> as the verb after another one sees them with the pinned mlr 6.24.0, over two
/// input files: a record that a verb held keeps the context it was read with (ADR-0240). The header of its file is part of that, which
/// <c>unsparsify --from-header</c> and <c>--only-header</c> show.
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

    private static readonly FixtureTreeBuilder HeaderFiles = new FixtureTreeBuilder()
        .AddFile("one.csv", "a,b\n3,2\n1,4\n")
        .AddFile("two.csv", "c,d,a\n5,6,7\n")
        .AddFile("names.csv", "e,f\n")
        .AddFile("empty.csv", string.Empty)
        .AddFile("list", "one.csv\ntwo.csv\n")
        .AddFile("repeated.csv", "a,a,b,,b\n1,2,3,4,5\n")
        .AddFile("ragged.csv", "a,b,c\n1\n4,5,6,7\n")
        .AddFile("blocks.csv", "a,b\n1,2\n\nc,d\n3,4\n\ne,f\n")
        .AddFile("one.tsv", "a\tb\\tz\n1\t2\n")
        .AddFile("one.txt", "a   b\n1   2\n\nc   d\n3   4\n")
        .AddFile("barred.txt", "+---+---+\n| a | b |\n+---+---+\n| 1 | 2 |\n+---+---+\n")
        .AddFile("box.txt", "┌───┬───┐\n│ a │ b │\n├───┼───┤\n│ 1 │ 2 │\n└───┴───┘\n")
        .AddFile("one.md", "| a | b |\n| --- | --- |\n| 1 | 2 |\n")
        .AddFile("one.dkvp", "a=1,b=2\n");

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

    [TestMethod]
    [Timeout(120_000)]
    [DataRow("one.csv", "--icsv")]
    [DataRow("one.csv", "--icsv", "--implicit-csv-header")]
    [DataRow("one.csv", "--icsv", "--records-per-batch", "1")]
    [DataRow("repeated.csv", "--icsv")]
    [DataRow("repeated.csv", "--icsv", "--no-dedupe-field-names")]
    [DataRow("ragged.csv", "--icsv", "--ragged")]
    [DataRow("ragged.csv", "--icsv", "--allow-ragged-csv-input", "--implicit-csv-header")]
    [DataRow("ragged.csv", "--icsvlite", "--ragged")]
    [DataRow("blocks.csv", "--icsvlite")]
    [DataRow("blocks.csv", "--icsvlite", "--implicit-csv-header")]
    [DataRow("one.tsv", "--itsv")]
    [DataRow("one.tsv", "--itsv", "--implicit-csv-header")]
    [DataRow("one.txt", "--ipprint")]
    [DataRow("one.txt", "--ipprint", "--fixed", "left-align")]
    [DataRow("barred.txt", "--ipprint", "--barred-input")]
    [DataRow("box.txt", "--ibox")]
    [DataRow("one.md", "--imd")]
    [DataRow("one.dkvp", "--idkvp")]
    public Task Run_HeaderOfEachFormat_MatchesMlr(string file, params string[] flags) =>
        this.AssertHeadersMatchAsync([.. flags, "--ojsonl"], ["cut", "-f", "a,1,c"], file);

    [TestMethod]
    [Timeout(120_000)]
    [DataRow("cat")]
    [DataRow("tac")]
    [DataRow("sort", "-nr", "a")]
    [DataRow("sort", "-nr", "a", "then", "tac")]
    [DataRow("rename", "a,q")]
    [DataRow("count")]
    [DataRow("count", "-g", "a")]
    [DataRow("count-distinct", "-f", "a")]
    [DataRow("count-similar", "-g", "a")]
    [DataRow("nest", "--ivar", ";", "-f", "b")]
    [DataRow("nest", "--explode", "--values", "--across-records", "--nested-fs", ";", "-f", "b")]
    [DataRow("reshape", "-i", "a,b", "-o", "k,v")]
    [DataRow("reshape", "-s", "a,b")]
    [DataRow("fraction", "-f", "a")]
    [DataRow("step", "-a", "shift_lead", "-f", "a")]
    [DataRow("top", "-f", "a")]
    [DataRow("uniq", "-a", "-n")]
    [DataRow("put", "-q", "emit {\"z\":NR};end{emit {\"y\":1}}")]
    [DataRow("head", "-n", "1", "then", "put", "end{emit {\"y\":1}}")]
    [DataRow("seqgen", "--start", "1", "--stop", "2")]
    [DataRow("join", "--np", "--ul", "-j", "a", "-f", "one.csv")]
    [DataRow("join", "-s", "--np", "--ul", "-j", "a", "-f", "one.csv")]
    [DataRow("join", "--ul", "--ur", "-j", "a", "-f", "repeated.csv")]
    [DataRow("join", "-s", "--ul", "--ur", "-j", "a", "-f", "repeated.csv")]
    [DataRow("join", "--np", "--ul", "-i", "csvlite", "-j", "z", "-f", "blocks.csv")]
    [DataRow("join", "-s", "--np", "--ul", "-i", "csvlite", "-j", "z", "-f", "blocks.csv")]
    [DataRow("join", "--np", "--ul", "-i", "dkvp", "-j", "z", "-f", "one.dkvp")]
    [DataRow("join", "-s", "--np", "--ul", "-i", "dkvp", "-j", "z", "-f", "one.dkvp")]
    public async Task Run_HeadersAfterVerb_MatchMlr(params string[] verb)
    {
        await this.AssertHeadersMatchAsync(["--icsv", "--ojsonl"], verb, "one.csv", "two.csv");
        await this.AssertHeadersMatchAsync(["--icsv", "--ojsonl"], verb, "two.csv", "names.csv", "empty.csv");
    }

    [TestMethod]
    [Timeout(120_000)]
    [DataRow("--icsv", "--files", "list")]
    [DataRow("--icsv", "--mfrom", "two.csv", "one.csv", "--")]
    [DataRow("-n", "--icsv")]
    public Task Run_HeadersOfFilesNamedByFlags_MatchMlr(params string[] flags) =>
        this.AssertHeadersMatchAsync([.. flags, "--ojsonl"], ["put", "unset $b;end{emit {\"y\":1}}"]);

    private async Task AssertHeadersMatchAsync(string[] flags, string[] verbs, params string[] files)
    {
        foreach (string flag in new[] { "--from-header", "--only-header" })
        {
            await MillerComparer.AssertMatchesWithWrittenFilesAsync(this.TestContext, HeaderFiles, new ChildProcessRunner(), [.. flags, .. verbs, "then", "unsparsify", flag, .. files]);
        }
    }

    private Task<ProcessResult> AssertMatchesAsync(params string[] arguments) =>
        MillerComparer.AssertMatchesWithWrittenFilesAsync(this.TestContext, Files, new ChildProcessRunner(), arguments);
}
