namespace Snip.Conformance.Miller;

/// <summary>Compares <c>-S</c>, <c>-A</c> and <c>-O</c>, which decide how a run infers types, with the pinned mlr 6.24.0.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerTypeInferenceDifferentialTests
{
    private const string Dkvp =
        "a=10,b=0x1F,c=0b101,d=0o17,e=+5,f=007,g=99999999999999999999,h=1.50,i=NaN,j=Inf,k=,l=abc,m=-0x10,n=1e3,o=true," +
        "p=0xffffffffffffffff,q=-08,r=1_000,s=-inf,t=.5,u=5.,v=1e400,w=-0,x=0x1ffffffffffffffffff\n";

    private const string Json =
        "{\"a\":10,\"b\":[1,2.50,\"3\",true,null,{\"x\":0,\"y\":-0,\"z\":\"\"}],\"c\":1.50,\"d\":\"7\",\"e\":true,\"f\":null,\"g\":99999999999999999999,\"h\":1E5,\"i\":{}}\n";

    private const string Csv = "g,x,y\n1,3,4\n1,20,5\n2,0x10,6\n2,1.5,7\n1,,8\n2,010,9\n1,100,abc\n";

    // Types, then arithmetic and the dot operator, which tell a string from a number that prints alike.
    private const string TypesAndArithmetic =
        "for(k,v in $*){$[k.\"_type\"]=typeof(v);$[k.\"_sum\"]=v+1;$[k.\"_product\"]=v*2;$[k.\"_bits\"]=v&7;$[k.\"_text\"]=v.v;$[k.\"_less\"]=v<9;$[k.\"_length\"]=strlen(v)}";

    private const string PrintTypes = "print typeof($a).typeof($f)";

    /// <summary>Gets every flag alone and every two in either order: the last decides.</summary>
    public static IEnumerable<string[]> Flags =>
        [["-S"], ["-A"], ["-O"], ["--infer-none"], ["--infer-int-as-float"], ["-S", "-A"], ["-A", "-S"], ["-S", "-O"], ["-O", "-S"], ["-A", "-O"], ["-O", "-A"]];

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DynamicData(nameof(Flags))]
    public async Task Run_Dkvp_MatchesMlr(params string[] flags)
    {
        await this.AssertSucceedsAlikeAsync(Dkvp, [.. flags, "--ojson", "put", TypesAndArithmetic]);
        await this.AssertSucceedsAlikeAsync(Dkvp, [.. flags, "--ojson", "cat"]);
        await this.AssertSucceedsAlikeAsync(Dkvp, [.. flags, "cat"]);
    }

    [TestMethod]
    [DynamicData(nameof(Flags))]
    public async Task Run_Csv_MatchesMlr(params string[] flags)
    {
        await this.AssertSucceedsAlikeAsync(Csv, [.. flags, "--icsv", "--ojson", "put", TypesAndArithmetic]);
        await this.AssertSucceedsAlikeAsync(Csv, [.. flags, "--csv", "cat"]);
    }

    [TestMethod]
    [DynamicData(nameof(Flags))]
    public async Task Run_Json_MatchesMlr(params string[] flags)
    {
        await this.AssertSucceedsAlikeAsync(Json, [.. flags, "--json", "put", "$t=typeof($a).typeof($c).typeof($d).typeof($e).typeof($f).typeof($g);$u=typeof($b[1]).typeof($b[3]).typeof($b[4]).typeof($b[5]).typeof($b[6][\"y\"]);$v=$a+$b[1]"]);
        await this.AssertSucceedsAlikeAsync(Json, [.. flags, "--ijson", "--oyaml", "cat"]);
        await this.AssertSucceedsAlikeAsync(Json, [.. flags, "--ijson", "--oxtab", "cat"]);
    }

    [TestMethod]
    [DynamicData(nameof(Flags))]
    public async Task Run_BooleanWordInAProgram_MatchesMlr(params string[] flags) => await this.AssertSucceedsAlikeAsync(
        "a=1,b=true\n",
        [.. flags, "--ojson", "put", "-s", "x=true", "$c=splita(\"true,1\",\",\");$d=splitnv(\"false,1\",\",\");$e=splitkv(\"a=true\",\"=\",\",\");$f=unformat(\"{}\",\"true\");$g=splitax(\"true\",\",\");$h=typeof(@x).typeof($b)"]);

    [TestMethod]
    [DataRow("-S")]
    [DataRow("-A")]
    [DataRow("-O")]
    public async Task Run_TextThatHoldsJson_MatchesMlr(string flag)
    {
        string[] json = [flag, "--json", "json-stringify", "then", "json-parse"];
        await this.AssertSucceedsAlikeAsync(Json, [.. json, "then", "put", "$t=typeof($a).typeof($b[1]).typeof($b[6][\"y\"]).typeof($d)"]);
        await this.AssertSucceedsAlikeAsync(Csv, flag, "--icsv", "--ojson", "json-parse", "-k", "then", "put", "$t=typeof($x)");
        await this.AssertSucceedsAlikeAsync(string.Empty, flag, "-n", "put", "end{print json_parse(\"{\\\"a\\\":[1,2.50,\\\"3\\\",null]}\");print typeof(json_parse(\"1\"))}");
    }

    /// <summary>Numbers at the edges of 64 bits, where a decimal int becomes a float and an octal one a string.</summary>
    [TestMethod]
    [DynamicData(nameof(Flags))]
    public async Task Run_NumbersAtTheEdgesOf64Bits_MatchMlr(params string[] flags) =>
        await this.AssertSucceedsAlikeAsync(
            "a=9223372036854775807,b=9223372036854775808,c=-9223372036854775808,d=-9223372036854775809,e=0x8000000000000000,f=0o1777777777777777777777," +
            "g=0777777777777777777777,h=01000000000000000000000,i=-01000000000000000000000,j=-01000000000000000000001,k=08000000000000000000000\n",
            [.. flags, "--ojson", "put", "for(k,v in $*){$[k.\"_type\"]=typeof(v);$[k.\"_sum\"]=v+1}"]);

    /// <summary>YAML input has types of its own, which no flag changes.</summary>
    [TestMethod]
    [DataRow("-S")]
    [DataRow("-A")]
    [DataRow("-O")]
    public async Task Run_Yaml_MatchesMlr(string flag) =>
        await this.AssertSucceedsAlikeAsync("- a: 10\n  b: [1, 2.50, \"3\", 0x1F, 017]\n", flag, "--iyaml", "--ojson", "put", "$t=typeof($a).typeof($b[1]).typeof($b[5]);$u=$a+1");

    [TestMethod]
    [DataRow("-S")]
    [DataRow("-A")]
    [DataRow("-O")]
    public async Task Run_FunctionsThatInferTypes_MatchMlr(string flag) =>
        await this.AssertSucceedsAlikeAsync(
            string.Empty,
            flag,
            "-n",
            "put",
            "-s",
            "x=3",
            "-s",
            "y=017",
            "end{print typeof(@x).typeof(@y).typeof(017).typeof(1);print splita(\"3,017,0x1F,2.5,\",\",\");print splitnv(\"3,017\",\",\");print splitkv(\"a=3,b=017\",\"=\",\",\");" +
            "print unformat(\"{}h{}m\",\"017h0x1fm\");print typeof(clean_whitespace(\" 3 \")).typeof(strip(\" 3 \"));print typeof(splitax(\"3\",\",\")[1])}");

    [TestMethod]
    [DataRow("sort", "-nf", "x")]
    [DataRow("sort", "-nr", "x")]
    [DataRow("sort", "-t", "x")]
    [DataRow("top", "-f", "x", "-a")]
    [DataRow("sec2gmt", "x")]
    [DataRow("sec2gmt", "-3", "x")]
    [DataRow("fill-empty", "-v", "010", "then", "put", "$t=typeof($x)")]
    [DataRow("fill-empty", "-S", "-v", "7", "then", "put", "$t=typeof($x)")]
    [DataRow("reshape", "-i", "x,y", "-o", "k,v", "then", "put", "$t=typeof($v)")]
    [DataRow("nest", "--explode", "--values", "--across-records", "--nested-fs", ".", "-f", "x", "then", "put", "$t=typeof($x)")]
    [DataRow("count-distinct", "-f", "x")]
    public async Task Run_Verbs_MatchMlr(params string[] verb)
    {
        foreach (string flag in (string[])["-S", "-A", "-O"])
        {
            await this.AssertMatchesAsync(Csv, [flag, "--icsv", "--ojson", .. verb]);
        }
    }

    /// <summary>Under <c>-S</c> some of these stop with an error, as mlr does.</summary>
    [TestMethod]
    [DataRow("stats1", "-a", "count,mode,min,max", "-f", "x")]
    [DataRow("stats1", "-a", "sum,mean,p50", "-f", "y", "-g", "g")]
    [DataRow("step", "-a", "delta,shift,rsum", "-f", "x")]
    [DataRow("merge-fields", "-a", "sum,max", "-f", "x,y", "-o", "o")]
    public async Task Run_Statistics_MatchMlr(params string[] verb)
    {
        foreach (string flag in (string[])["-S", "-A", "-O"])
        {
            await this.AssertMatchesAsync(Csv, [flag, "--icsv", "--ojson", .. verb]);
        }
    }

    [TestMethod]
    [DataRow("-S", "seqgen", "--start", "1", "--stop", "3")]
    [DataRow("-A", "seqgen", "--start", "1", "--stop", "3", "then", "put", "$t=typeof($i)")]
    [DataRow("seqgen", "--start", "1", "--stop", "2", "then", "tee", "-S", "out")]
    [DataRow("seqgen", "--start", "010", "--stop", "9", "then", "tee", "-O", "out")]
    [DataRow("-S", "seqgen", "--start", "010", "--stop", "9", "then", "tee", "-O", "out")]
    [DataRow("-S", "--igen", "--gen-start", "1", "--gen-stop", "3", "cat")]
    [DataRow("-A", "--igen", "--gen-start", "1", "--gen-stop", "3", "put", "$t=typeof($i)")]
    public async Task Run_GeneratedNumbers_MatchMlr(params string[] arguments) => await this.AssertMatchesAsync(string.Empty, arguments);

    /// <summary>A verb that takes main flags takes these for the whole run, the verbs before it included; <c>put -S</c> changes nothing.</summary>
    [TestMethod]
    [DataRow("put", "-q", PrintTypes, "then", "tee", "-S", "out")]
    [DataRow("-A", "put", "-q", PrintTypes, "then", "split", "-S", "-n", "1")]
    [DataRow("-S", "put", "-A", "-q", PrintTypes)]
    [DataRow("tee", "-S", "out", "then", "put", "-q", PrintTypes, "--", "-A")]
    [DataRow("put", "-S", "-q", PrintTypes)]
    [DataRow("-S", "put", "-S", "-q", PrintTypes)]
    [DataRow("join", "-S", "-i", "csv", "-l", "a", "-r", "a", "-j", "a", "--ul", "-f", "in.csv", "then", "put", "$t=typeof($b)")]
    [DataRow("join", "-S", "-i", "csv", "-j", "a", "--ul", "-f", "in.csv", "then", "put", "$t=typeof($b)", "then", "tee", "-A", "out")]
    [DataRow("put", "-s", "z=1", "-q", "print typeof(@z).typeof($a)", "then", "tee", "-S", "o1", "then", "tee", "-A", "o2")]
    public async Task Run_VerbFlags_MatchMlr(params string[] arguments) => await this.AssertSucceedsAlikeAsync("a=1,f=010\n", arguments);

    [TestMethod]
    [DataRow]
    [DataRow("-A")]
    [DataRow("-O")]
    [DataRow("-n")]
    public async Task Run_FlagInMlrrc_MatchesMlr(params string[] flags)
    {
        Dictionary<string, string> environment = new() { ["MLRRC"] = "strings.mlrrc" };

        (ProcessResult result, _) = await MillerComparer.AssertMatchesCountingStartedCommandsAsync(
            this.TestContext, environment, [.. flags, "--icsv", "--ojson", "put", "$t=typeof($a)", "in.csv"]);

        Assert.AreEqual(0, result.ExitCode);
    }

    /// <summary>Deep enough to overflow a stack that held one call per level.</summary>
    [TestMethod]
    [DataRow("-S")]
    [DataRow("-A")]
    public async Task Run_JsonNested20000Deep_MatchesMlr(string flag)
    {
        const int Depth = 20_000;
        string deep = "{\"a\":" + new string('[', Depth) + "1" + new string(']', Depth) + "}\n";

        await this.AssertSucceedsAlikeAsync(deep, flag, "--ijson", "--ojsonl", "cat");
    }

    private async Task AssertSucceedsAlikeAsync(string standardInput, params string[] arguments) =>
        Assert.AreEqual(0, (await this.AssertMatchesAsync(standardInput, arguments)).ExitCode);

    private Task<ProcessResult> AssertMatchesAsync(string standardInput, params string[] arguments) =>
        MillerComparer.AssertMatchesWithInputAsync(this.TestContext, standardInput, arguments);
}
