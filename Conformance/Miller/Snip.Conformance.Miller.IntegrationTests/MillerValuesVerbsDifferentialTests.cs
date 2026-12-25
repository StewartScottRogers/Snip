namespace Snip.Conformance.Miller;

/// <summary>Compares the verbs that rewrite field values (<c>sub</c>, <c>gsub</c>, <c>ssub</c>, <c>clean-whitespace</c>, <c>format-values</c>, <c>sec2gmtdate</c>, <c>latin1-to-utf8</c>, <c>utf8-to-latin1</c>) with the pinned mlr 6.24.0.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerValuesVerbsDifferentialTests
{
    private const string Words = "abc=hello,bcd=5,x=,y=hollow\n";
    private const string Numbers = "a=0x1F,b=1_000,c=-0b11,d=1e5,e=Inf,f=NaN,g=+5,h=1.500,i=,j=abé\"c`,k=true,l=007\n";
    private const string Nested = "{\"a\":\"abc é\",\"b\":{\"c\":\"abc é\"},\"d\":[\"abc\"],\"e\":true,\"f\":null,\"g\":{},\"h\":\"\",\"i\":-3,\"j\":1.5}\n";
    private const string NestedWhitespace = "{\"b\":{\"c  d\":\"a  b\"},\"d\":[\"a  b\"],\"e\":{},\"f\":[],\"g\":[1,{\"x\":\" y  z\\n\"}],\"h\":true,\"i\":null,\"j\":\" 010 \",\" k  k \":1.50,\"l\":\" true \"}\n";

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("sub")]
    [DataRow("gsub")]
    [DataRow("ssub")]
    [DataRow("clean-whitespace")]
    [DataRow("format-values")]
    [DataRow("sec2gmtdate")]
    [DataRow("latin1-to-utf8")]
    [DataRow("utf8-to-latin1")]
    public async Task Run_HelpAndUnknownFlag_MatchMlr(string verb)
    {
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, verb, "--help")).ExitCode);
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, verb, "-h")).ExitCode);
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, "help", "verb", verb)).ExitCode);
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesAsync(TestContext, verb, "-q")).ExitCode);
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesAsync(TestContext, verb, "--nosuch", "a", "b")).ExitCode);
    }

    [TestMethod]
    [DataRow("sub")]
    [DataRow("sub", "-f")]
    [DataRow("sub", "-f", "a")]
    [DataRow("sub", "-f", "a", "x")]
    [DataRow("sub", "-r", "x", "y")]
    [DataRow("gsub", "-f")]
    [DataRow("gsub", "-a", "x")]
    [DataRow("ssub", "-f")]
    [DataRow("ssub", "x", "y")]
    [DataRow("format-values", "-i")]
    [DataRow("format-values", "-f")]
    [DataRow("format-values", "-s")]
    [DataRow("format-values", "-n", "-s")]
    [DataRow("sec2gmtdate")]
    public async Task Run_MissingValue_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesAsync(TestContext, arguments)).ExitCode);

    [TestMethod]
    [DataRow("sub", "-f", "abc,bcd,y", "l", "X")]
    [DataRow("sub", "-f", "", "l", "X")]
    [DataRow("sub", "-a", "^$", "X")]
    [DataRow("sub", "-a", "", "X")]
    [DataRow("sub", "-a", "l", "")]
    [DataRow("sub", "-r", "-f", "^a,\"^Y\"i", "(l+)", "<\\1\\0\\2>")]
    [DataRow("sub", "-f", "/^A/i", "-r", "l", "X")]
    [DataRow("sub", "-r", "-a", "l", "X")]
    [DataRow("sub", "-a", "-r", "l", "X")]
    [DataRow("sub", "-a", "-f", "y", "l", "X")]
    [DataRow("sub", "-f", "y", "-a", "l", "X")]
    [DataRow("sub", "-a", "l", "a\\tb")]
    [DataRow("sub", "-a", "l", "\\x41\\u00e9\\101\\q\\\\\\U0001f600\\xc3\\xa9")]
    [DataRow("sub", "-a", "l", "\\\\1")]
    [DataRow("sub", "-a", "l", "\\541\\18\\x4\\u12\\ud800\\?\\a")]
    [DataRow("sub", "-a", "\"L\"i", "X")]
    [DataRow("sub", "-a", "(?P<n>l)(l)", "\\2\\1-")]
    [DataRow("gsub", "-f", "abc,y", "l", "X")]
    [DataRow("gsub", "-r", "-f", "b", "[aeiou]", "<\\0>")]
    [DataRow("gsub", "-a", "", "X")]
    [DataRow("gsub", "-a", "(a+)+$", "X")]
    [DataRow("gsub", "-a", "l", "\\t")]
    [DataRow("gsub", "-f", "nosuch", "(", "X")]
    [DataRow("ssub", "-f", "abc", "l", "X")]
    [DataRow("ssub", "-r", "-f", "^[ab]", "l", "X")]
    [DataRow("ssub", "-a", "\\x6c", "\\1\\t")]
    [DataRow("ssub", "-a", "", "X")]
    [DataRow("ssub", "-a", "(", "X")]
    [DataRow("ssub", "-a", ".", "X")]
    [DataRow("sub", "-a", "hello", "", "then", "put", "$t=typeof($abc)")]
    [DataRow("sub", "-a", "hello", "12", "then", "put", "$t=typeof($abc)")]
    public async Task Run_Substitution_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, Words, arguments)).ExitCode);

    [TestMethod]
    [DataRow("sub", "-a", "(", "X")]
    [DataRow("gsub", "-a", "[", "X")]
    [DataRow("gsub", "-a", "a)", "X")]
    [DataRow("sub", "-a", "l(?=o)", "X")]
    [DataRow("sub", "-a", "(?<=h)e", "X")]
    [DataRow("sub", "-a", "(l)\\1", "X")]
    [DataRow("sub", "-r", "-f", "(", "l", "X")]
    [DataRow("gsub", "-r", "-f", "a,b(", "l", "X")]
    [DataRow("ssub", "-r", "-f", "[a", "l", "X")]
    public async Task Run_RegexThatDoesNotCompile_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, Words, arguments)).ExitCode);

    [TestMethod]
    [DataRow("format-values")]
    [DataRow("format-values", "-n")]
    [DataRow("format-values", "-i", "%08llx")]
    [DataRow("format-values", "-i", "%s", "-f", "%s")]
    [DataRow("format-values", "-i", "%.2lf", "-f", "%d")]
    [DataRow("format-values", "-n", "-f", "%d")]
    [DataRow("format-values", "-n", "-f", "%.3le")]
    [DataRow("format-values", "-n", "-f", "%s")]
    [DataRow("format-values", "-f", "%8.3lf", "-s", "[%8s]")]
    [DataRow("format-values", "-s", "%-8s|", "-i", "%-8d|")]
    [DataRow("format-values", "-s", "%08.2s")]
    [DataRow("format-values", "-s", "%d", "-i", "%5q", "-f", "%v")]
    [DataRow("format-values", "-s", "%q")]
    [DataRow("format-values", "-s", "%+q")]
    [DataRow("format-values", "-s", "%#q")]
    [DataRow("format-values", "-s", "%#v")]
    [DataRow("format-values", "-s", "%T")]
    [DataRow("format-values", "-s", "%*s")]
    [DataRow("format-values", "-s", "%.*s")]
    [DataRow("format-values", "-s", "%lls")]
    [DataRow("format-values", "-s", "%_x")]
    [DataRow("format-values", "-s", "%5.")]
    [DataRow("format-values", "-s", "%", "-i", "%", "-f", "%")]
    [DataRow("format-values", "-s", "%99999999999s", "-i", "%99999999999d", "-f", "%.99999999999lf")]
    [DataRow("format-values", "-s", "%2000000000s", "-i", "%2000000000d", "-f", "%2000000000d")]
    [DataRow("format-values", "-s", "%é|", "-i", "%1.2.3d", "-f", "%1.2.3d")]
    [DataRow("-O", "format-values")]
    [DataRow("clean-whitespace")]
    public async Task Run_FormatValues_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, Numbers, arguments)).ExitCode);

    [TestMethod]
    [DataRow("format-values", "-i", "%d%s")]
    [DataRow("format-values", "-i", "")]
    [DataRow("format-values", "-f", "x", "-s", "y")]
    [DataRow("format-values", "-s", "%%")]
    [DataRow("cat", "then", "put", "print 3", "then", "format-values", "-n", "-i", "x")]
    [DataRow("format-values", "-s", "x", "then", "nosuch")]
    public async Task Run_FormatItCannotUse_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, Numbers, arguments)).ExitCode);

    [TestMethod]
    [DataRow("clean-whitespace")]
    [DataRow("clean-whitespace", "-k")]
    [DataRow("clean-whitespace", "--keys-only")]
    [DataRow("clean-whitespace", "-v")]
    [DataRow("clean-whitespace", "--values-only")]
    [DataRow("clean-whitespace", "-k", "-v")]
    [DataRow("clean-whitespace", "-v", "-k")]
    [DataRow("clean-whitespace", "then", "put", "$t=typeof(${a b})")]
    public async Task Run_CleanWhitespace_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, " a  b = 1  ,ab= x \t  y ,a b=3,c=   ,\td=é  é\n", arguments)).ExitCode);

    [TestMethod]
    [DataRow("sec2gmtdate", "a,b,c,d,e,f,a,nosuch")]
    [DataRow("sec2gmtdate", "b")]
    [DataRow("sec2gmtdate", "--")]
    [DataRow("sec2gmtdate", "a", "then", "put", "$t=typeof($a)")]
    public async Task Run_Sec2GmtDate_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, "a=1,b=1500000000.7,c=,d=x,e=-3,f=0xff\n", arguments)).ExitCode);

    [TestMethod]
    [DataRow("sub", "-a", "b", "X")]
    [DataRow("gsub", "-a", "[a-z]", "X")]
    [DataRow("ssub", "-r", "-f", ".", "a", "X")]
    [DataRow("format-values", "-s", "<%s>")]
    [DataRow("format-values", "-n")]
    [DataRow("clean-whitespace", "-k")]
    [DataRow("sec2gmtdate", "a,b,d,e,f,g,h,i,j")]
    [DataRow("latin1-to-utf8")]
    public async Task Run_JsonValues_MatchMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, Nested, ["--json", .. arguments])).ExitCode);

    [TestMethod]
    [DataRow("latin1-to-utf8", "a=é,é=日,n=5,z=\n")]
    [DataRow("utf8-to-latin1", "a=abc,é=日,n=5,z=\n")]
    public async Task Run_Latin1_MatchesMlr(string verb, string input) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, input, verb)).ExitCode);

    [TestMethod]
    [DataRow]
    [DataRow("-O")]
    [DataRow("-S")]
    [DataRow("-A")]
    [DataRow("--ojsonl")]
    [DataRow("--ocsv")]
    [DataRow("--oxtab")]
    [DataRow("-C")]
    public async Task Run_CleanWhitespaceOnNestedValues_MatchesMlr(params string[] flags)
    {
        const string Types = "for(k,v in $*){$[k.\"_type\"]=typeof(v)}";
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, NestedWhitespace, ["--json", .. flags, "clean-whitespace"])).ExitCode);
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, NestedWhitespace, ["--json", .. flags, "clean-whitespace", "-v", "then", "put", Types])).ExitCode);
    }

    [TestMethod]
    [DataRow]
    [DataRow("-O")]
    public async Task Run_CleanWhitespaceThenTypeof_MatchesMlr(params string[] flags) => Assert.AreEqual(
        0,
        (await MillerComparer.AssertMatchesWithInputAsync(TestContext, "a= 010 ,b= -08 ,c= 0x1F ,d= true\n", [.. flags, "clean-whitespace", "then", "put", "$t=typeof($a).typeof($b).typeof($c).typeof($d);$u=$a+1;$v=typeof(clean_whitespace(\" 010 \"))"])).ExitCode);

    [TestMethod]
    [DataRow("fill-empty", "-v", "true")]
    [DataRow("-S", "fill-empty", "-v", "false")]
    [DataRow("fill-empty", "-S", "-v", "true")]
    public async Task Run_FillEmptyWithABooleanWord_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, "a=1,b=\n", ["--ojson", .. arguments])).ExitCode);

    /// <summary>These functions take the JSON text of a map or an array.</summary>
    [TestMethod]
    [DataRow("format(\"{}:{}\",[1,2],{\"a\":3})")]
    [DataRow("leftpad([1,2],10,\"*\")")]
    [DataRow("rightpad({\"a\":1},14,\"*\")")]
    [DataRow("leftpad(\"a\",20,[1])")]
    [DataRow("leftpad([1],\"a\",\"b\")")]
    [DataRow("substr0([1,2],1,3)")]
    [DataRow("substr1({\"a\":1},1,3)")]
    [DataRow("clean_whitespace({\"a  b\":[1,[\" 2  3 \"],{\"q\":{}}]})")]
    [DataRow("contains([1,2],\"1\")")]
    [DataRow("index(\"a[1]\",[1])")]
    public async Task Run_TextFunctionOnACollection_MatchesMlr(string expression) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, "-n", "put", $"end{{print {expression}}}")).ExitCode);
}
