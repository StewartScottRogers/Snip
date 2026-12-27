namespace Snip.Conformance.Miller;

/// <summary>Compares <c>flatten</c>, <c>unflatten</c>, <c>json-parse</c> and <c>json-stringify</c> with the pinned mlr 6.24.0.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerNestingVerbsDifferentialTests
{
    private const string Nested = """{"a":{"b":1,"c":[1,{"d":2}]},"e":{},"f":[],"g":"x","a.b":7}""" + "\n";

    private const string Flat = "a.1=1,a.2=2,b.x=3,c={},d=[],e:1=4,g..h=5,g=6\n";

    private const string JsonTexts =
        "a=1;b=[1, 2];c={\"x\":{\"y\":1}};d=null;e=;f=abc;g=0x1F;h=\"x\";i=tru;j=true;k=1 2;l={\"a\":1;m=[1,];n={\"a\":1,\"a\":2};" +
        "o=01;p=-;q=1.5e3;r=.5;s= 7;t={1:2};u=\"a\\qb\";v=[1 2];w=nullx;x=\"\\u00e9\\ud83d\";y=+1;z=-0x3\n";

    private const string JsonValues = """{"a":{"x":[1,{"y":2}],"z":"q\"r"},"b":[1,2],"c":"s","d":1.50,"e":"[1,","f":true,"g":null,"h":"","i":{},"j":"(error)"}""" + "\n";

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("flatten", "--help")]
    [DataRow("unflatten", "-h")]
    [DataRow("json-parse", "--help")]
    [DataRow("json-stringify", "--help")]
    [DataRow("help", "verb", "flatten")]
    public async Task Run_Help_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, arguments)).ExitCode);

    [TestMethod]
    [DataRow("flatten", "-x")]
    [DataRow("flatten", "-f")]
    [DataRow("flatten", "-s")]
    [DataRow("unflatten", "-x")]
    [DataRow("unflatten", "-f")]
    [DataRow("unflatten", "-s")]
    [DataRow("json-parse", "-x")]
    [DataRow("json-parse", "-f")]
    [DataRow("json-stringify", "-x")]
    [DataRow("json-stringify", "-f")]
    [DataRow("json-stringify", "-k")]
    public async Task Run_BadFlag_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesAsync(TestContext, arguments)).ExitCode);

    [TestMethod]
    [DataRow("--json", "flatten")]
    [DataRow("--json", "flatten", "-f", "a")]
    [DataRow("--json", "flatten", "-f", "e,a", "-s", ":")]
    [DataRow("--json", "flatten", "-f", "")]
    [DataRow("--json", "flatten", "-s", "")]
    [DataRow("--ijson", "--ojson", "--flatsep", "@", "flatten")]
    [DataRow("--ijson", "--ojson", "--flatsep", "@", "flatten", "-s", ":")]
    [DataRow("--ijson", "--ocsv", "flatten")]
    [DataRow("--ijson", "--ocsv", "flatten", "-f", "a", "-s", ":")]
    [DataRow("--ijson", "--ocsv", "--flatsep", "@", "flatten", "-f", "e")]
    [DataRow("--ijson", "--oxtab", "--no-auto-flatten", "flatten", "-f", "e")]
    [DataRow("--json", "flatten", "then", "unflatten")]
    [DataRow("--json", "flatten", "then", "put", "$t=typeof($e).NR")]
    public Task Run_Flatten_MatchesMlr(params string[] arguments) =>
        MillerComparer.AssertMatchesWithInputAsync(TestContext, Nested, arguments);

    /// <summary>With CSV input, mlr unflattens for JSON and YAML output unless <c>flatten</c> is the last verb.</summary>
    [TestMethod]
    [DataRow("""{"a":{"b":1}}""", "flatten")]
    [DataRow("""{"a":{"b":1}}""", "flatten", "-f", "a")]
    [DataRow("""{"a":{"b":1}}""", "flatten", "then", "cat", "then", "flatten")]
    [DataRow("""{"a":{"b":1}}""", "cat", "then", "flatten")]
    [DataRow("""{"a.b":1}""", "flatten")]
    [DataRow("""{"a":{"b":1}}""", "flatten", "then", "cat")]
    public async Task Run_FlattenInTheChainOfCsvInput_MatchesMlr(string record, params string[] verbs)
    {
        foreach (string format in new[] { "--ojson", "--ojsonl", "--oyaml" })
        {
            await MillerComparer.AssertMatchesAsync(TestContext, ["-n", "--icsv", format, "put", "end{emit1 " + record + "}", "then", .. verbs]);
        }
    }

    [TestMethod]
    [DataRow("unflatten")]
    [DataRow("--ojson", "unflatten")]
    [DataRow("--ojson", "unflatten", "then", "unflatten")]
    [DataRow("--ojson", "unflatten", "-f", "a")]
    [DataRow("--ojson", "--no-auto-unflatten", "unflatten", "-f", "a,c")]
    [DataRow("--ojson", "--no-auto-unflatten", "unflatten", "-f", "")]
    [DataRow("--ojson", "--no-auto-unflatten", "unflatten", "-s", ":")]
    [DataRow("--ojson", "--no-auto-unflatten", "--flatsep", ":", "unflatten")]
    [DataRow("--ojson", "--no-auto-unflatten", "--flatsep", ":", "unflatten", "-s", ".", "-f", "a")]
    [DataRow("--ojson", "--no-auto-unflatten", "unflatten", "-s", "")]
    [DataRow("--ocsv", "unflatten", "-f", "b")]
    [DataRow("--ocsv", "unflatten", "-s", ":")]
    [DataRow("--oxtab", "--no-auto-flatten", "unflatten", "-f", "b")]
    [DataRow("--ojson", "unflatten", "then", "put", "$t=typeof($a)")]
    public Task Run_Unflatten_MatchesMlr(params string[] arguments) =>
        MillerComparer.AssertMatchesWithInputAsync(TestContext, Flat, arguments);

    /// <summary>With <c>-f</c>, unlike without it, a name that splits into an empty key is not taken as it is.</summary>
    [TestMethod]
    [DataRow("a.b=1,a.=2")]
    [DataRow("a.b.=5")]
    [DataRow("a.b=1,a..c=2")]
    [DataRow("a=1,a..c=2")]
    [DataRow("a=1,a.=2")]
    [DataRow("a=1,a.b..c=2")]
    [DataRow("a={},a.b.c.=2")]
    [DataRow("a=[],a.1=2")]
    [DataRow("a..c=2,a.b=1")]
    [DataRow("a.=1,b=2")]
    [DataRow("a..b=1,b=2")]
    public Task Run_UnflattenNamedFieldWithEmptyKey_MatchesMlr(string record) =>
        MillerComparer.AssertMatchesWithInputAsync(TestContext, record + "\n", "--ojson", "unflatten", "-f", "a");

    [TestMethod]
    [DataRow("json-parse")]
    [DataRow("--ojson", "json-parse")]
    [DataRow("--ojson", "json-parse", "-k")]
    [DataRow("--ojson", "json-parse", "-f", "a,c,e,zz")]
    [DataRow("--ojson", "json-parse", "-k", "-f", "e,l,n")]
    [DataRow("--ojson", "json-parse", "-f", "")]
    [DataRow("-O", "--ojson", "json-parse")]
    [DataRow("--ocsv", "json-parse")]
    [DataRow("--oxtab", "json-parse", "then", "put", "for(k,v in $*){$[k]=typeof(v)}")]
    [DataRow("--ojson", "json-parse", "then", "json-stringify")]
    [DataRow("--ojson", "json-stringify")]
    [DataRow("--ojson", "json-stringify", "then", "json-parse")]
    [DataRow("json-stringify", "-f", "a,g,h")]
    public Task Run_JsonVerbOnText_MatchesMlr(params string[] arguments) =>
        MillerComparer.AssertMatchesWithInputAsync(TestContext, JsonTexts, ["--ifs", ";", .. arguments]);

    [TestMethod]
    [DataRow("--json", "json-parse")]
    [DataRow("--json", "json-parse", "-k")]
    [DataRow("--json", "json-stringify")]
    [DataRow("--json", "json-stringify", "--jvstack")]
    [DataRow("--json", "json-stringify", "--jvstack", "--no-jvstack")]
    [DataRow("--json", "json-stringify", "--jvstack", "-f", "a,b")]
    [DataRow("--ijson", "--oxtab", "json-stringify", "--jvstack")]
    [DataRow("--ijson", "--ocsv", "json-stringify", "-f", "a")]
    [DataRow("--ijson", "--ojson", "put", "-q", "emit {\"b\":bytes(\"ab\")}", "then", "json-stringify")]
    [DataRow("--ijson", "--ojson", "put", "-q", "emit {\"b\":bytes(\"ab\")}", "then", "json-parse")]
    public Task Run_JsonVerbOnValues_MatchesMlr(params string[] arguments) =>
        MillerComparer.AssertMatchesWithInputAsync(TestContext, JsonValues, arguments);

    /// <summary>A walk that calls itself for each level ends .NET in a stack overflow at this depth.</summary>
    [TestMethod]
    [DataRow("--ojsonl", "json-parse")]
    [DataRow("--ojsonl", "json-parse", "then", "json-stringify")]
    [DataRow("--ocsv", "json-parse")]
    [DataRow("--ocsv", "json-parse", "then", "flatten", "-s", ":")]
    [DataRow("--ojsonl", "json-parse", "then", "flatten", "then", "unflatten")]
    public Task Run_DeeplyNestedArrays_MatchesMlr(params string[] arguments) =>
        MillerComparer.AssertMatchesWithInputAsync(TestContext, "a=" + new string('[', 10_000) + new string(']', 10_000) + "\n", arguments);

    [TestMethod]
    public Task Run_HundredThousandOpeningBrackets_MatchesMlr() =>
        MillerComparer.AssertMatchesWithInputAsync(TestContext, "a=" + new string('[', 100_000) + "\n", "json-parse");
}
