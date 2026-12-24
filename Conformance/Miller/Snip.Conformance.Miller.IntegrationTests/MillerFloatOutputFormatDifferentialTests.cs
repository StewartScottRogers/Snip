namespace Snip.Conformance.Miller;

/// <summary>Compares how <c>--ofmt</c>, <c>--ofmte</c>, <c>--ofmtf</c>, <c>--ofmtg</c> and <c>MLR_OFMT</c> write floats with the pinned mlr 6.24.0.</summary>
/// <remarks><c>KnownDifferences.txt</c> lists what is not compared: a format, width or precision over 1,100.</remarks>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerFloatOutputFormatDifferentialTests
{
    private static readonly FixtureTreeBuilder Files = new FixtureTreeBuilder()
        .AddFile("f.csv", "a,b\n1,0.1234567\n2,3\n")
        .AddFile("h.csv", "a,b\n1,0.7654321\n")
        .AddFile("i.csv", "a,b\n1,0.5555555\n")
        .AddFile("g.csv", "k,x,y,z\npan,0.1234567,5.4321e3,-0.00001234\npan,0.12349,1234567.891,3\neks,1.5,2.5,+0.25\nwye,.5,1e300,0x10\neks,2.25,-7.0,1e21\npan,1.,017,abc\n");

    private static readonly string[][] Outputs = [["--icsv", "--ojson"], ["--csv"], ["--icsv", "--odkvp"]];

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("%.3f")]
    [DataRow("%.3lf")]
    [DataRow("%.3llf")]
    [DataRow("%.3e")]
    [DataRow("%.3g")]
    [DataRow("%d")]
    [DataRow("%x")]
    [DataRow("%s")]
    [DataRow("[%s]")]
    [DataRow("")]
    [DataRow("%")]
    [DataRow("%.3fX")]
    [DataRow("%08.3lf")]
    [DataRow("%5d")]
    [DataRow("%-9.2f")]
    [DataRow("%+.2f")]
    [DataRow("%_d")]
    [DataRow("%_f")]
    [DataRow("%.1100f")]
    [DataRow("%1100d")]
    [DataRow("%.2000000000f")]
    [DataRow("%999999999d")]
    public async Task Cat_WithOfmt_MatchesMlr(string format)
    {
        foreach (string[] output in Outputs)
        {
            await this.AssertMatchesAsync(0, [], [.. output, "--ofmt", format, "cat", "f.csv"]);
            await this.AssertMatchesAsync(0, [], [.. output, "--ofmt", format, "cat", "g.csv"]);
        }
    }

    [TestMethod]
    [DataRow("$c=$b.\"x\";$d=string($b);$e=format(\"{}\",$b);$f=6 . 0.5;$g=$b==0.1234567;$h=typeof($b)")]
    [DataRow("$c=fmtnum($b,\"%.5f\");$d=fmtifnum($b,\"%.5f\");$e=fmtnum($b,\"%s\");$f=strlen($b);$g=strlen(string($b));$h=$b*2")]
    [DataRow("$c={\"p\":$b,\"q\":[$b,$b*2,{\"r\":$b}]};$d=[$b,$b]")]
    [DataRow("$c=minlen([$b,1.55555]);$d=maxlen([$b*1]);$e=distinct_count([$b,0.12345]);$f=distinct_count([$b*1,$b*1.00001]);$g=mode([$b,0.12345,0.12345]);$h=antimode([$b*1])")]
    [DataRow("$c=joinv([$b,$b*2],\",\");$d=splitax($b,\".\")[1];$e=$b=~\"^0.123$\";$f=sub(string($b),\"3\",\"y\");$g=toupper($b)")]
    [DataRow("tee > stdout,$*")]
    public async Task Put_WithOfmt_MatchesMlr(string program)
    {
        foreach (string[] output in Outputs)
        {
            await this.AssertMatchesAsync(0, [], [.. output, "--ofmt", "%.3f", "put", program, "f.csv"]);
            await this.AssertMatchesAsync(0, [], [.. output, "--ofmt", "%.3fX", "put", program, "f.csv"]);
        }
    }

    /// <summary>These change the fields from record to record, for which CSV output stops.</summary>
    [TestMethod]
    [DataRow("print $b;print [$b];dump $*;@s[$a]=$b;end{emit @s,\"a\";emitp @s;dump}")]
    [DataRow("map m={};m[string($b)]=$b;$*=mapsum($*,m)")]
    [DataRow("ENV[\"X\"]=$b;$c=ENV[\"X\"];$[[2]]=\"n\".$b")]
    public async Task Put_ChangingTheFieldsWithOfmt_MatchesMlr(string program)
    {
        await this.AssertMatchesAsync(0, [], ["--icsv", "--ojson", "--ofmt", "%.3f", "put", program, "f.csv"]);
        await this.AssertMatchesAsync(0, [], ["--icsv", "--odkvp", "--ofmt", "%.3f", "put", program, "f.csv"]);
        await this.AssertMatchesAsync(1, [], ["--csv", "--ofmt", "%.3f", "put", program, "f.csv"]);
    }

    [TestMethod]
    [DataRow("count-distinct", "-f", "x")]
    [DataRow("count-similar", "-g", "x")]
    [DataRow("filter", "$x < 0.1234")]
    [DataRow("grep", "x=0.123,")]
    [DataRow("nest", "--ivar", ";", "-f", "x")]
    [DataRow("nest", "--explode", "--values", "--across-fields", "-f", "x", "--nested-fs", ".")]
    [DataRow("join", "-j", "x", "-f", "g.csv")]
    [DataRow("sort", "-f", "x")]
    [DataRow("sort", "-nr", "x")]
    [DataRow("stats1", "-a", "mean,min,max,minlen,maxlen,mode,antimode,distinct_count,p50", "-f", "x", "-g", "k")]
    [DataRow("stats1", "-a", "count", "-f", "k", "-g", "x")]
    [DataRow("merge-fields", "-a", "sum,minlen,maxlen,distinct_count,mode", "-f", "x,y", "-o", "out")]
    [DataRow("step", "-a", "shift,delta,ewma", "-d", "0.1", "-f", "x")]
    [DataRow("summary")]
    [DataRow("template", "-f", "x,new,k")]
    [DataRow("top", "-f", "x", "-a")]
    [DataRow("uniq", "-g", "x")]
    [DataRow("uniq", "-a", "-c")]
    [DataRow("fill-empty", "-v", "1.23456")]
    [DataRow("format-values", "-f", "%.5lf")]
    [DataRow("json-stringify", "-f", "x", "then", "json-parse", "-f", "x")]
    [DataRow("histogram", "-f", "x", "--lo", "0", "--hi", "3", "--nbins", "3")]
    [DataRow("tee", "--ofmt", "%.1f", "out.csv")]
    [DataRow("split", "-g", "x")]
    public async Task Verb_WithOfmt_MatchesMlr(params string[] verb) =>
        await this.AssertMatchesAsync(0, [], ["--icsv", "--ojson", "--ofmt", "%.3f", .. verb, "g.csv"]);

    [TestMethod]
    [DataRow("--oxtab")]
    [DataRow("--opprint")]
    [DataRow("--opprint", "--barred")]
    [DataRow("--onidx")]
    [DataRow("--omd")]
    [DataRow("--otsv")]
    [DataRow("--oyaml")]
    [DataRow("--ojsonl")]
    [DataRow("--ojson", "--jvquoteall")]
    [DataRow("--ojson", "-S")]
    [DataRow("--ojson", "-A")]
    public async Task Cat_WithOfmtToAnotherFormat_MatchesMlr(params string[] flags)
    {
        await this.AssertMatchesAsync(0, [], ["--icsv", .. flags, "--ofmt", "%.3f", "cat", "g.csv"]);
        await this.AssertMatchesAsync(0, [], ["--icsv", .. flags, "--ofmt", "%9.3f", "cat", "g.csv"]);
    }

    [TestMethod]
    [DataRow("%.2f", "cat")]
    [DataRow("%.2f", "--ofmt", "%.4f", "cat")]
    [DataRow("%.2f", "--ofmt", "", "cat")]
    [DataRow("%.2f", "--ofmte", "3", "cat")]
    [DataRow("%.2f", "--ofmtf", "3", "cat")]
    [DataRow("%.2f", "--ofmtg", "3", "cat")]
    [DataRow("%.2f", "-S", "cat")]
    [DataRow("%'.3f", "cat", DisplayName = "a quote, which mlr on Windows reports in arguments")]
    [DataRow("%.2000000000f", "cat")]
    [DataRow("", "cat")]
    [DataRow("abc", "--ofmt", "%.1f", "cat")]
    public async Task Cat_WithMlrOfmt_MatchesMlr(string variable, params string[] arguments) =>
        await this.AssertMatchesAsync(0, new() { ["MLR_OFMT"] = variable }, ["--csv", .. arguments, "f.csv"]);

    [TestMethod]
    [DataRow("--ofmt", "abc", "cat", "f.csv")]
    [DataRow("--ofmt", "%.3f %.3f", "cat", "f.csv")]
    [DataRow("--ofmt", "abc", "put", "$x=", "f.csv")]
    [DataRow("--ofmt", "abc", "version")]
    [DataRow("--ofmt", "abc", "--tz", "No/Such", "cat", "f.csv")]
    [DataRow("--ofmt", "abc", "nosuchverb")]
    [DataRow("--ofmt", "abc", "-I", "cat", "f.csv")]
    [DataRow("--ofmt")]
    public async Task Run_WithAnUnusableFormat_MatchesMlr(params string[] arguments) => await this.AssertMatchesAsync(1, [], arguments);

    /// <summary>Each file of <c>-I</c> reads <c>MLR_OFMT</c> anew, and an empty one leaves the last format in force.</summary>
    [TestMethod]
    [DataRow("--ofmt", "%.3f", "cat")]
    [DataRow("put", "ENV[\"MLR_OFMT\"]=FILENAME==\"f.csv\"?\"%.2f\":\"\"")]
    [DataRow("put", "ENV[\"MLR_OFMT\"]=\"%.1f\"")]
    [DataRow("--ofmt", "%.3f", "put", "print $b;$c=$b.\"x\"")]
    public async Task Run_InPlace_MatchesMlr(params string[] arguments) =>
        await this.AssertMatchesAsync(0, [], ["-I", "--csv", .. arguments, "f.csv", "h.csv", "i.csv"]);

    [TestMethod]
    public async Task Run_InPlaceWithAProgramThatSetsAnUnusableFormat_MatchesMlr() =>
        await this.AssertMatchesAsync(1, [], ["-I", "--csv", "put", "ENV[\"MLR_OFMT\"]=\"abc\"", "f.csv", "h.csv"]);

    private async Task AssertMatchesAsync(int exitCode, Dictionary<string, string?> environment, string[] arguments)
    {
        (ProcessResult result, _) = await MillerComparer.AssertMatchesOnFilesCountingStartedCommandsAsync(TestContext, Files, environment, string.Empty, arguments);
        Assert.AreEqual(exitCode, result.ExitCode);
    }
}
