using System.Text.Json;

namespace Snip.Conformance.Miller;

/// <summary>Compares YAML output (<c>--oyaml</c>) with the pinned mlr 6.24.0.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerYamlOutputDifferentialTests
{
    private const string Nested =
        """
        {"a":1,"b":{"c":2,"d":[3,{"e":4,"f":[5,[6,7],[]]},{}]},"g":[],"h":{},"i":null,"j":true}
        {}
        {"a":{"b":{"c":{"d":{"e":[[[{"f":"x\ny"}]]]}}}},"k\nl":{"m":1},"n":[{"o\np":[1]},"q"]}
        """;

    // Numbers in each base and out of range, words, dates, spaces, indicators, quotes, control characters, emoji and line ends.
    private static readonly string[] Texts =
    [
        "", "5", "-5", "+5", "007", "08", "1_000", "_1", "0x1F", "-0x1f", "0x", "0xFFFFFFFFFFFFFFFF", "0x1FFFFFFFFFFFFFFFF", "-0x8000000000000000",
        "-0x8000000000000001", "+0x7FFFFFFFFFFFFFFF", "+0x8000000000000000", "0b101", "0b102", "0b-101", "0B-101", "-0b11", "0o17", "0o-17", "0O17", "0o18",
        "99999999999999999999", "1.5", "1.", ".5", ".", ".e5", "1e5", "1e", "1e400", ".5e999", "1e-400", "-.5E+3", "+.inf", ".inf", "-.INF", ".iNf", "inf", "NaN", ".nan",
        "1:30", "1:60", "12:30:45.5", "-1_0:5", "190:20:30", "true", "True", "tRue", "false", "yes", "Yes", "yEs", "no", "on", "off", "y", "N", "null", "Null", "~", "~x", "<<", "=",
        "2026-12-23", "2026-2-3", "2026-02-30", "2024-02-29", "2023-02-29", "1900-02-29", "0000-02-29", "2026-13-01", "2026-00-01", "2026-01-00", "26-12-23",
        "2026-12-23T01:02:03Z", "2026-12-23t1:2:3.5+01:00", "2026-12-23T01:02:03", "2026-12-23T01:02:03+0100", "2026-12-23T01:02:03+24:60", "2026-12-23T01:02:03-25:00",
        "2026-12-23 01:02:03", "2026-12-23   1:2:3,25", "2026-12-23 24:00:00", "2026-12-23 01:60:00", "2026-12-23 01:02:03Z", "2026-12-23 ", "2026-12-2301:02:03",
        " x", "x ", "  ", " ", "x  y", "#x", "x#", "x #y", "x\t#y", "x: y", "x:y", "x:", ": x", ":x", ":", "- x", "-x", "-", "--", "---", "---x", "...", "...x", "? x", "?x", "?",
        "[x", "]", "{x", "}", ",x", "x,y", "&x", "*x", "!x", "|x", ">x", "%x", "@x", "`x", "'x", "x'y", "it's: y", "\"x", "x\"y", "x\\y", "\"it's\": y",
        "\t", "x\ty", "x\t", "\u0000", "\u0007\b\u000b\f\u001b", "x\u007f", "x\u0085y", "x\u00a0y", "\u00ad", "\u00e9", "\u2028", "x\u2028y", "x\u2029", "\u2028x", "x\u2028\u2029y'z", "x\u2028 y",
        "\ufeffx y", "x\ufeff", "\ufffd", "\uffff", "\ue000", "\ud83d\ude00", "x\ud83d\ude00y", "\u65e5\u672c",
        "\n", "\n\n", "x\ny", "x\n", "x\n\n", "\nx", " x\ny", "\n  x\ny", "x\n  y\nz", "x \ny", "x\ny ", "x\n\n\ny", "x\n\ty", "x\r\ny", "x\ry", "x\n#y", "x\n- y: z", "x\u2028\ny", "x\ny\u2028", "\ud83d\ude00\nx", "\n\tx",
    ];

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("--icsv", "--oyaml", "cat", "in.csv")]
    [DataRow("--icsv", "--oyaml", "--no-yarray", "cat", "in.csv")]
    [DataRow("--c2y", "cat", "shapes.csv")]
    [DataRow("--c2y", "--no-yarray", "cat", "gaps.csv")]
    [DataRow("--c2y", "put", "$new.x=1;$new.y=2", "in.csv")]
    [DataRow("--c2y", "--no-auto-unflatten", "put", "$new.x=1", "in.csv")]
    [DataRow("--ijsonl", "--oyaml", "cat", "sparse.jsonl")]
    [DataRow("--icsv", "--oyaml", "filter", "false", "in.csv")]
    [DataRow("--icsv", "--oyaml", "--no-yarray", "filter", "false", "in.csv")]
    [DataRow("-n", "--oyaml", "cat")]
    [DataRow("-n", "--oyaml", "--no-yarray", "cat")]
    [DataRow("--icsv", "--oyaml", "put", "-q", "tee > stdout, $*", "in.csv")]
    [DataRow("--icsv", "--oyaml", "--no-yarray", "put", "-q", "tee > stdout, $*", "in.csv")]
    [DataRow("--icsv", "--oyaml", "put", "print \"x\"", "in.csv")]
    [DataRow("--icsv", "--ojson", "put", "--oyaml", "-q", "tee > stdout, $*", "in.csv")]
    public async Task Records_WrittenAsYaml_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, arguments)).ExitCode);

    [TestMethod]
    [DataRow("--ijson", "--oyaml", "cat")]
    [DataRow("--ijson", "--oyaml", "--no-yarray", "cat")]
    [DataRow("--ijson", "--oyaml", "put", "$a = {\"x\": [$a, {}, []]}")]
    [DataRow("--ijson", "--oyaml", "put", "-q", "tee > stdout, $*")]
    [DataRow("--ijson", "--oyaml", "--no-yarray", "put", "-q", "tee > stdout, $*")]
    public async Task NestedJson_WrittenAsYaml_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, Nested, arguments)).ExitCode);

    [TestMethod]
    [DataRow("--oyaml")]
    [DataRow("--oyaml", "--no-yarray")]
    public async Task Texts_AsValuesKeysAndElements_MatchesMlr(params string[] flags)
    {
        string input = string.Concat(Texts.Select(Record));

        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, input, ["--ijson", .. flags, "cat"])).ExitCode);
    }

    /// <summary>Every text of one to four characters from a set that reaches each rule for quotes; the texts mlr refuses have a test of their own.</summary>
    [TestMethod]
    [DataRow(4, " \t\n:#-x")]
    [DataRow(4, "\n\u2028 'x")]
    [DataRow(4, "01-:_.e")]
    [DataRow(4, "0box+-1")]
    [DataRow(3, "\"\\\r\u0085\u00a0\ufeff\u00e9?,[&!<=~yn.")]
    public async Task EveryShortText_MatchesMlr(int longest, string characters)
    {
        List<string> texts = [string.Empty];
        for (int first = 0, length = 1; length <= longest; length++)
        {
            int end = texts.Count;
            texts.AddRange(texts[first..end].SelectMany(text => characters.Select(character => text + character)).ToList());
            first = end;
        }

        string input = string.Concat(texts.Where(text => !(text.StartsWith('\t') && text.Contains('\n', StringComparison.Ordinal))).Select(Record));

        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, input, "--ijson", "--oyaml", "cat")).ExitCode);
    }

    [TestMethod]
    public async Task LongTexts_AsValuesAndKeys_MatchesMlr()
    {
        string[] texts =
        [
            new('k', 128), new('k', 129), new('\u00e9', 64), new('\u00e9', 65), new('5', 128), new('5', 129), new('5', 400), "'" + new string('k', 127),
            string.Join(' ', Enumerable.Repeat("word", 300)), string.Join("# ", Enumerable.Repeat("word: ", 300)) + "x", new('x', 100_000), string.Join('\n', Enumerable.Repeat("line", 5000)),
        ];

        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, string.Concat(texts.Select(Record)), "--ijson", "--oyaml", "cat")).ExitCode);
    }

    [TestMethod]
    [DataRow("[1,-1,0,-0,1.0,-0.50,0.0,-0.0,1.500,1e5,1e6,1E+06,100000.0,1000000.0,999999.5,123456789.25,1234567890123456789012]")]
    [DataRow("[0.0001,0.00001,0.00012345,1e-5,-1.5e-10,1e100,1e300,1.7976931348623157e308,5e-324,2.2250738585072014e-308,0.1,1e21,1e22]")]
    [DataRow("[9223372036854775807,-9223372036854775808,9223372036854775808,99999999999999999999,123456789012]")]
    [DataRow("[[],{},[[]],[{}],{\"a\":{}},{\"a\":[]},null,true,false]")]
    public async Task NumbersAndEmptyCollections_MatchesMlr(string array) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, "{\"a\":" + array + "}", "--ijson", "--oyaml", "cat")).ExitCode);

    [TestMethod]
    [DataRow("a=0x1F,b=0b11,c=0o17,d=007,e=1_000,f=+5,g=1.,h=.5,i=-0x1,j=1e3,k=Inf,l=NaN,m=-inf,n=0xFFFFFFFFFFFFFFFF,o=true,p=08.5,q=1.2.3\n", "cat")]
    [DataRow("a=0x1F,b=0b11,c=1.50\n", "-O", "cat")]
    [DataRow("a=0x1F,b=6,c=1.50\n", "put", "$d=$a+1;$e=$b/4;$f=$b*1000000.5;$g=$a.\"\";$h=1/0;$i=-1/0;$j=$b==6;$k=bytes(\"ab\");$l=$c*1;$m=1/3;$n=2**70")]
    [DataRow("a=1\n", "put", "-q", "@f=func(a) {return a}; emit {\"a\":@nosuch,\"b\":asserting_not_null(1)}")]
    [DataRow("a=3\n", "put", "-q", "f=func(a) {return a}; emit {\"a\":f}")]
    public async Task NumbersOfEachBaseAndComputed_MatchesMlr(string input, params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, input, ["--oyaml", .. arguments])).ExitCode);

    /// <summary>A separator given as a byte is the one text of snip's that holds a byte that is not UTF-8.</summary>
    [TestMethod]
    [DataRow("$b=OFS;$c=OFS.\"x\";$[OFS.OFS]=1")]
    [DataRow("$b=gsub(\"0123456789012345678901234567890123456789012345678901234567890\",\"[0-9]\",\"y\").OFS;$[$b.$b]={\"c\":[$b]};$[$b]=1")]
    public async Task BytesThatAreNotUtf8_AreBase64_MatchesMlr(string expression) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, "a=1\n", "--oyaml", "--ofs", @"\xff", "put", expression)).ExitCode);

    /// <summary>mlr cannot write a text of two lines or more that starts with a tab, whatever holds it, and stops there.</summary>
    [TestMethod]
    [DataRow("{\"b\":1}{\"a\":\"\\tx\\ny\"}", "--oyaml")]
    [DataRow("{\"b\":1}{\"a\":\"\\tx\\ny\"}", "--oyaml", "--no-yarray")]
    [DataRow("{\"a\":[{\"\\t\\n\":1}]}", "--oyaml")]
    public async Task TabBeforeSeveralLines_IsRefused_MatchesMlr(string input, params string[] flags) =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, input, ["--ijson", .. flags, "cat"])).ExitCode);

    private static string Record(string text)
    {
        string json = JsonSerializer.Serialize(text);
        return $"{{\"v\":{json},{JsonSerializer.Serialize(text + "k")}:[{json},[{json}]],\"m\":{{{json}:{json},\"n\":{{\"o\":{json},{json}:{{\"p\":1}}}}}}}}\n";
    }
}
