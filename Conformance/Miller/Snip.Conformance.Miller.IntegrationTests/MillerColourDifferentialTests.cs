namespace Snip.Conformance.Miller;

/// <summary>Compares when and in which colours names, values and help are written with the pinned mlr 6.24.0. Neither program writes to a terminal here.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerColourDifferentialTests
{
    private static readonly FixtureTreeBuilder Files = new FixtureTreeBuilder()
        .AddFile("same.dkvp", "a=1,b=,c=x y\na=333,b=0x1F,c=\n")
        .AddFile("different.dkvp", "a=1\n\nb=2,ccc=\na=,b=x y\n")
        .AddFile("other.dkvp", "a=5,b=6,c=7\n")
        .AddFile("quoted.json", "{\"a,b\":\"x\\\"y\",\"n\":\"1\\n2\",\"é\":\"日本\",\"e\":\"\\u001b[31mred\\u001b[0m\\u0007\",\"\\u001b]0;t\\u0007\":1}\n")
        .AddFile("nested.json", "{\"a\":1.50,\"m\":{\"x\":[1,{\"y\":0x1F}],\"e\":{},\"f\":[]},\"s\":\"q\\\"z\\u001b\",\"n\":null,\"t\":true}\n")
        .AddFile("colours.mlrrc", "always-color\nkey-color red\nhelp-color blue\n");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("--odkvp")]
    [DataRow("--ocsv")]
    [DataRow("--ocsv", "--quote-all")]
    [DataRow("--ocsv", "--headerless-csv-output")]
    [DataRow("--ocsvlite")]
    [DataRow("--otsv")]
    [DataRow("--ojson")]
    [DataRow("--ojson", "--jvquoteall")]
    [DataRow("--ojson", "--no-jvstack")]
    [DataRow("--ojsonl")]
    [DataRow("--oxtab")]
    [DataRow("--oxtab", "--xvright")]
    [DataRow("--oxtab", "--ops", "::")]
    [DataRow("--opprint")]
    [DataRow("--opprint", "--right")]
    [DataRow("--opprint", "--barred")]
    [DataRow("--opprint", "--barred", "--right")]
    [DataRow("--opprint", "--barred-unicode")]
    [DataRow("--opprint", "--right-align-numeric")]
    [DataRow("--obox")]
    [DataRow("--omd")]
    [DataRow("--omd", "--md-aligned")]
    [DataRow("--ousv")]
    [DataRow("--oasv")]
    [DataRow("--onidx")]
    [DataRow("--oyaml")]
    public async Task Cat_AlwaysColouredInEachFormat_MatchesMlr(params string[] format)
    {
        foreach (string[] input in new string[][] { ["cat", "same.dkvp"], ["cat", "different.dkvp"], ["--ijson", "cat", "quoted.json"], ["--ijson", "cat", "nested.json"], ["--ijson", "--no-auto-flatten", "cat", "nested.json"] })
        {
            await this.AssertMatchesAsync([], ["-C", .. format, .. input]);
            await this.AssertMatchesAsync([], ["-C", "--key-color", "red", "--value-color", "33", .. format, .. input]);
        }
    }

    [TestMethod]
    [DataRow("red")]
    [DataRow("plain")]
    [DataRow("bold")]
    [DataRow("reverse")]
    [DataRow("bold-red")]
    [DataRow("red-bold")]
    [DataRow("bold-underline-170")]
    [DataRow("red-blue")]
    [DataRow("orchid")]
    [DataRow("0")]
    [DataRow("7")]
    [DataRow("8")]
    [DataRow("15")]
    [DataRow("16")]
    [DataRow("255")]
    [DataRow("256")]
    [DataRow("300")]
    [DataRow("+5")]
    [DataRow("007")]
    [DataRow("9223372036854775807")]
    [DataRow("9223372036854775808")]
    [DataRow("nosuch")]
    [DataRow("RED")]
    [DataRow("")]
    [DataRow("-1")]
    [DataRow("bold-")]
    [DataRow("\u001b[31m")]
    public async Task Cat_Colour_MatchesMlrFromFlagAndVariable(string colour)
    {
        await this.AssertMatchesAsync([], ["-C", "--key-color", colour, "cat", "same.dkvp"]);
        await this.AssertMatchesAsync([], ["-C", "--value-color", colour, "cat", "same.dkvp"]);
        await this.AssertMatchesAsync(new() { ["MLR_KEY_COLOR"] = colour, ["MLR_VALUE_COLOR"] = colour, ["MLR_HELP_COLOR"] = colour }, ["-C", "cat", "same.dkvp"]);
        await this.AssertMatchesAsync(new() { ["MLR_HELP_COLOR"] = colour }, ["-C", "help", "verb", "cat"]);
    }

    [TestMethod]
    public async Task Cat_EveryColourCode_MatchesMlr()
    {
        // One run each would take minutes, so each run shows two codes.
        for (int code = 0; code < 256; code += 2)
        {
            await this.AssertMatchesAsync([], ["-C", "--key-color", $"{code}", "--value-color", $"{code + 1}", "cat", "other.dkvp"]);
        }
    }

    [TestMethod]
    [DataRow(null, null, null)]
    [DataRow("1", null, null)]
    [DataRow("0", null, null)]
    [DataRow("", null, null)]
    [DataRow("1", "1", null)]
    [DataRow("1", null, "1")]
    [DataRow("1", "", "")]
    [DataRow(null, "1", null)]
    [DataRow(null, null, "1")]
    public async Task Cat_ColourVariablesAndFlags_MatchMlr(string? always, string? no, string? millerNo)
    {
        Dictionary<string, string?> environment = new() { ["MLR_ALWAYS_COLOR"] = always, ["NO_COLOR"] = no, ["MLR_NO_COLOR"] = millerNo, ["MLR_KEY_COLOR"] = "blue" };
        foreach (string[] flags in new string[][] { [], ["-C"], ["-M"], ["-C", "-M"], ["-M", "-C"], ["--always-color"], ["--no-color"], ["-C", "--key-color", "green"], ["--key-color", "green"] })
        {
            await this.AssertMatchesAsync(environment, [.. flags, "cat", "same.dkvp"]);
        }
    }

    [TestMethod]
    [DataRow("cat")]
    [DataRow("-M", "cat")]
    [DataRow("--key-color", "green", "cat")]
    [DataRow("--norc", "cat")]
    [DataRow("help", "verb", "cat")]
    [DataRow("-K")]
    public async Task Run_ColoursInMlrrc_MatchMlr(params string[] arguments) =>
        await this.AssertMatchesAsync(new() { ["MLRRC"] = "colours.mlrrc" }, arguments);

    /// <summary>mlr keeps the colours in global variables, so a verb's flags count for the whole run and the last one wins.</summary>
    [TestMethod]
    [DataRow("put", "-C", "$d=1")]
    [DataRow("-C", "put", "-M", "$d=1")]
    [DataRow("put", "-C", "$d=1", "then", "put", "-M", "$e=1")]
    [DataRow("put", "-M", "$d=1", "then", "put", "-C", "$e=1")]
    [DataRow("put", "-C", "begin{print {\"a\":1}}", "then", "put", "-M", "$d=1")]
    [DataRow("put", "-M", "begin{print {\"a\":1}}", "then", "put", "-C", "$d=1")]
    [DataRow("filter", "-C", "true", "then", "cat")]
    [DataRow("-C", "put", "-q", "-M", "tee > stdout, $*")]
    [DataRow("put", "-q", "-C", "tee > stdout, $*")]
    [DataRow("put", "-q", "-C", "tee > stdout, $*", "then", "put", "-q", "-M", "tee > stdout, $*")]
    [DataRow("put", "-q", "--key-color", "red", "-C", "tee > stdout, $*", "then", "put", "-q", "--value-color", "blue", "--key-color", "green", "tee > stdout, $*")]
    [DataRow("-C", "--key-color", "red", "put", "-q", "--value-color", "blue", "emit $*")]
    [DataRow("tee", "-C", "out")]
    [DataRow("-C", "tee", "-M", "out")]
    [DataRow("-C", "tee", "out")]
    [DataRow("-C", "tee", "--ojson", "out")]
    [DataRow("tee", "-C", "out", "then", "tee", "-M", "out2")]
    [DataRow("split", "-C", "-n", "1")]
    [DataRow("-C", "split", "-g", "a")]
    [DataRow("join", "-C", "-j", "a", "-f", "same.dkvp")]
    [DataRow("join", "--key-color", "red", "-j", "a", "-f", "same.dkvp", "then", "put", "-C", "$d=1")]
    [DataRow("cat", "--", "-C")]
    [DataRow("put", "-M", "$d=1", "--", "-C")]
    public async Task Run_ColourFlagsOfVerbs_MatchMlr(params string[] arguments) =>
        await this.AssertMatchesAsync([], [.. arguments, "same.dkvp"]);

    [TestMethod]
    [DataRow("print $a;printn $b;print $*;print [1,$b];print")]
    [DataRow("eprint $*;eprintn {\"a\":[{}]};eprint 3")]
    [DataRow("print > stderr, $*;print > stdout, $*;print > \"out\", $*")]
    [DataRow("dump;dump $*;dump $a;dump \"s\";edump;@x[1]=$*;dump;dump @x;edump")]
    [DataRow("dump > \"out\", $*")]
    [DataRow("tee > \"out\", $*")]
    [DataRow("tee > $a.\".txt\", $*")]
    [DataRow("tee > stderr, $*")]
    [DataRow("emit > \"out\", $*")]
    [DataRow("emit > stderr, $*")]
    [DataRow("emit > stdout, $*")]
    [DataRow("@s[$a]=$*;end{emit @s,\"k\";emitp @s,\"k\";emitp @s;emitf @s}")]
    [DataRow("emit1 {\"a\":{\"b\":[1,{}]}}")]
    [DataRow("emit mapsum($*,{\"m\":{\"n\":[1,2]}})")]
    public async Task Put_OutputStatementsAlwaysColoured_MatchMlr(string program)
    {
        await this.AssertMatchesAsync([], ["-C", "put", "-q", program, "same.dkvp"]);
        await this.AssertMatchesAsync([], ["-C", "--ojson", "put", "-q", program, "same.dkvp"]);
        await this.AssertMatchesAsync([], ["-C", "--oxtab", "put", program, "same.dkvp"]);
    }

    /// <summary>Only with <c>-q</c>: snip writes a command's output before the records, mlr after them (BL-532).</summary>
    [TestMethod]
    [DataRow("print | \"sort\", $a")]
    [DataRow("emit | \"sort\", $*")]
    [DataRow("tee | \"sort\", $*")]
    public async Task Put_OutputToACommandAlwaysColoured_MatchesMlr(string program)
    {
        await this.AssertMatchesAsync([], ["-C", "put", "-q", program, "same.dkvp"]);
        await this.AssertMatchesAsync([], ["-C", "--ojson", "put", "-q", program, "same.dkvp"]);
    }

    /// <summary>mlr colours a map or an array whenever it becomes text, also when that text is data.</summary>
    [TestMethod]
    [DataRow("$c=json_stringify($m);$d=json_stringify($m,true);$e=json_stringify($a);$f=json_stringify($s)")]
    [DataRow("$c=string($m);$d=string([1,2]);$e=string($a)")]
    [DataRow("$c=splitax([1,2],\",\");$d=joinkv({\"a\":[1]},\"=\",\",\");$e=joinv({\"a\":{\"b\":1}},\",\")")]
    [DataRow("$c=gsub(string($m),\"x\",\"yy\");$d=toupper($m);$e=[1]=~\"0m\"")]
    [DataRow("$c=minlen([[1],[22]]);$d=maxlen([$m]);$e=mode([$m,$m]);$f=distinct_count([[1],[1]]);$g=antimode([[1],[2]])")]
    [DataRow("$c=sort([[12],[1]]);$d=json_parse(json_stringify($m))")]
    [DataRow("ENV[\"X\"]=$m;$c=ENV[\"X\"]")]
    [DataRow("$c=strlen(json_stringify($m));$d=format_values($m) ?? 1")]
    public async Task Put_NestedValuesAsTextAlwaysColoured_MatchMlr(string program)
    {
        await this.AssertMatchesAsync([], ["-C", "--json", "put", program, "nested.json"]);
        await this.AssertMatchesAsync([], ["-C", "--ijson", "--ocsv", "--no-auto-flatten", "put", program, "nested.json"]);
    }

    [TestMethod]
    [DataRow("json-stringify")]
    [DataRow("json-stringify", "--jvstack")]
    [DataRow("json-stringify", "then", "json-parse")]
    [DataRow("json-stringify", "-f", "a,s", "then", "json-parse", "-k")]
    [DataRow("nest", "--evar", ";", "-f", "m")]
    [DataRow("nest", "--explode", "--values", "--across-fields", "-f", "m", "--nested-fs", ",")]
    [DataRow("count-distinct", "-f", "m")]
    [DataRow("count-similar", "-g", "m")]
    [DataRow("stats1", "-a", "mode,antimode,minlen,maxlen,distinct_count", "-f", "m")]
    [DataRow("summary")]
    [DataRow("sort", "-f", "m")]
    [DataRow("top", "-f", "a", "-g", "m")]
    [DataRow("grep", "x")]
    [DataRow("sec2gmt", "a")]
    [DataRow("reorder", "-e", "-f", "a")]
    [DataRow("altkv")]
    public async Task Verb_NestedValuesAlwaysColoured_MatchMlr(params string[] verb) =>
        await this.AssertMatchesAsync([], ["-C", "--json", .. verb, "nested.json"]);

    /// <summary>The order of nested values is that of their coloured texts.</summary>
    [TestMethod]
    [DataRow("sort", "-f", "x")]
    [DataRow("sort", "-c", "x")]
    [DataRow("count-distinct", "-f", "x")]
    [DataRow("stats1", "-a", "min,max,mode,maxlen", "-f", "x")]
    public async Task Verb_SeveralNestedValues_MatchMlr(params string[] verb)
    {
        const string Program = "end{for(v in [[12],[1],[1,2],{\"a\":1},{\"a\":12},{}]){emit1 {\"x\":v}}}";
        await this.AssertMatchesAsync([], ["-C", "-n", "--ojson", "put", Program, "then", .. verb]);
        await this.AssertMatchesAsync([], ["-M", "-n", "--ojson", "put", Program, "then", .. verb]);
    }

    [TestMethod]
    [DataRow("-C", "-I", "cat")]
    [DataRow("-I", "cat")]
    [DataRow("-C", "-I", "put", "print {\"x\":1};tee > stdout, $*;$b=2")]
    [DataRow("-I", "put", "-C", "$b=1", "then", "put", "--key-color", "red", "$c=2")]
    [DataRow("-C", "-I", "put", "-M", "$b=1")]
    [DataRow("-I", "put", "ENV[\"MLR_ALWAYS_COLOR\"]=\"1\";ENV[\"MLR_KEY_COLOR\"]=\"red\"")]
    public async Task Run_InPlace_MatchesMlr(params string[] arguments)
    {
        await this.AssertMatchesAsync([], [.. arguments, "same.dkvp", "other.dkvp"]);
        await this.AssertMatchesAsync(new() { ["MLR_ALWAYS_COLOR"] = "1" }, [.. arguments, "same.dkvp", "other.dkvp"]);
    }

    [TestMethod]
    [DataRow("put", "ENV[\"NO_COLOR\"]=\"1\";ENV[\"MLR_ALWAYS_COLOR\"]=\"\"")]
    public async Task Run_InPlaceWithAProgramThatChangesTheVariables_MatchesMlr(params string[] verb) =>
        await this.AssertMatchesAsync(new() { ["MLR_ALWAYS_COLOR"] = "1" }, ["-I", .. verb, "same.dkvp", "other.dkvp"]);

    [TestMethod]
    [DataRow("help", "verb", "cat", "nosuch", "sort")]
    [DataRow("help", "function", "strlen", "nosuch", "+", "\\.")]
    [DataRow("help", "keyword", "emit", "nosuch", "all")]
    [DataRow("help", "flag", "--ofs")]
    [DataRow("help", "usage-functions-by-class")]
    [DataRow("help", "list-verbs")]
    [DataRow("help", "topics")]
    [DataRow("help", "output-colorization")]
    [DataRow("help", "output-colorization-flags")]
    [DataRow("help", "separator-flags")]
    [DataRow("help", "comments-in-data-flags")]
    [DataRow("help", "type-arithmetic-info")]
    [DataRow("help")]
    [DataRow("sort", "--help")]
    [DataRow("-L")]
    [DataRow("-F")]
    [DataRow("-K")]
    [DataRow("-f")]
    [DataRow("-k")]
    [DataRow("--list-color-names")]
    [DataRow("--list-color-codes")]
    [DataRow("version")]
    public async Task Run_Help_MatchesMlr(params string[] arguments)
    {
        await this.AssertMatchesAsync([], arguments);
        await this.AssertMatchesAsync([], ["-C", .. arguments]);
        await this.AssertMatchesAsync(new() { ["MLR_ALWAYS_COLOR"] = "1", ["MLR_HELP_COLOR"] = "blue" }, arguments);
        await this.AssertMatchesAsync([], ["-C", "--help-color", "170", .. arguments]);
        await this.AssertMatchesAsync([], ["-C", "-M", .. arguments]);
    }

    private async Task AssertMatchesAsync(Dictionary<string, string?> environment, string[] arguments)
    {
        // The neutral MLR_NO_COLOR would win over MLR_ALWAYS_COLOR.
        environment = new(environment);
        environment.TryAdd("MLR_NO_COLOR", null);
        await MillerComparer.AssertMatchesOnFilesCountingStartedCommandsAsync(TestContext, Files, environment, string.Empty, arguments);
    }
}
