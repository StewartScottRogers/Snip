namespace Snip.Conformance.Miller;

/// <summary>Compares how <c>snip data</c> and the pinned mlr 6.24.0 accept, refuse and match regular expressions, wherever Miller takes one.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerRegexDifferentialTests
{
    private const string Names = "abc=1,_d=2,é1=3,x y=4,α=5,1b=6\n";
    private const string Lines = "x=α\nx=a\nx=1\nx=:\nx=\u0663\nx=é\nx=*\nx=_\n";

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("sub(\"abc\",\"(?=a)\",\"x\")")]
    [DataRow("\"abc\"=~\"(?=a)\"")]
    [DataRow("\"abc\"!=~\"(\"")]
    [DataRow("sub(\"abc\",\"a**\",\"x\")")]
    [DataRow("gsub(\"abc\",\"(a)\\1\",\"x\")")]
    [DataRow("strmatchx(\"abc\",\"\\p{Old_Italic}\")")]
    [DataRow("any([\"abc\"],func(e){return e=~\"a{2,1}\"})")]
    public async Task Put_PatternGoRefuses_MatchesMlr(string expression) =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesAsync(TestContext, "-n", "put", $"end{{print {expression}}}")).ExitCode);

    [TestMethod]
    [DataRow("aaa", "(?U)a+")]
    [DataRow("1ab:2", "[[:alpha:]]+")]
    [DataRow("x\u06633", @"\d")]
    [DataRow("éa", @"\w")]
    [DataRow("aéb", @"a\b")]
    [DataRow("Kk\u212A", "(?i)k+")]
    public async Task Put_PatternDotNetReadsOtherwise_MatchesMlr(string text, string pattern)
    {
        string program = $"end{{t=\"{text}\"; print sub(t,\"{pattern}\",\"<\\0>\"); print gsub(t,\"{pattern}\",\"<\\0>\"); print t=~\"{pattern}\"; print \"\\0\"; print regextract(t,\"{pattern}\"); print strmatchx(t,\"{pattern}\")}}";

        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, "-n", "put", program)).ExitCode);
    }

    /// <summary>mlr's lexer refuses these escapes inside a string literal, so the pattern comes from <c>put -s</c>.</summary>
    [TestMethod]
    [DataRow("aαb", @"\p{Greek}")]
    [DataRow("a*b", @"\Q*\E")]
    [DataRow("1A2", @"\x{41}")]
    [DataRow("a_b", @"\_")]
    public async Task Put_PatternFromAVariable_MatchesMlr(string text, string pattern)
    {
        const string Program = "end{print sub(@t,@p,\"<\\0>\"); print gsub(@t,@p,\"<\\0>\"); print @t=~@p; print regextract(@t,@p); print strmatchx(@t,@p)}";

        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, "-n", "put", "-s", "t=" + text, "-s", "p=" + pattern, Program)).ExitCode);
    }

    [TestMethod]
    [DataRow("aa", "(a*)+")]
    [DataRow("aa", "(|a)*")]
    [DataRow("aab", "(a|b*)*")]
    [DataRow("abab", "(?:(a)|b)*")]
    [DataRow("abc", "(a)|(b)")]
    [DataRow("aaa", "(?U)(a+)(a*)")]
    [DataRow("aaaa", "(a){2,3}")]
    [DataRow("aaaa", "(a){2,}?")]
    [DataRow("abcd", "(?:a|ab)(c|bcd)")]
    [DataRow("xx1", @"(?P<n>x)(?P<n>x)|(\d)")]
    public async Task Put_Captures_MatchMlr(string text, string pattern)
    {
        string program = $"end{{print strmatchx(\"{text}\",\"{pattern}\"); if (\"{text}\"=~\"{pattern}\") {{print \"<\\0><\\1><\\2><\\3>\"}} print sub(\"{text}\",\"{pattern}\",\"<\\1><\\2>\"); print gsub(\"{text}\",\"{pattern}\",\"<\\1>\")}}";

        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, "-n", "put", program)).ExitCode);
    }

    [TestMethod]
    [DataRow("=[[:alpha:]]")]
    [DataRow(@"=\d")]
    [DataRow(@"=\w")]
    [DataRow(@"=\W")]
    [DataRow(@"a$")]
    [DataRow(@"\p{Greek}$")]
    [DataRow(@"=\Q*\E")]
    [DataRow(@"=\_")]
    public async Task Grep_Pattern_MatchesMlr(string pattern) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, Lines, "grep", pattern)).ExitCode);

    [TestMethod]
    [DataRow("cut", "-r", "-f", @"^\w+$")]
    [DataRow("cut", "-x", "-r", "-f", @"^[[:alpha:]]+$,^\d")]
    [DataRow("cut", "-r", "-f", @"""^\p{greek}""i")]
    [DataRow("having-fields", "--any-matching", @"^\p{Greek}")]
    [DataRow("rename", "-r", @"^(\w)(.*)$,\2_\1")]
    [DataRow("rename", "-g", @"(?P<n>[[:alpha:]]),<$n>${n}$1$01$$")]
    [DataRow("rename", "-g", "(?P<n>z)|(?P<n>b),<$n>")]
    [DataRow("reorder", "-e", "-f", @"abc")]
    [DataRow("reshape", "-i", "abc,_d", "-o", "k,v")]
    [DataRow("reshape", "-r", @"^\w+$", "-o", "k,v")]
    [DataRow("merge-fields", "-k", "-a", "sum", "-f", @"^\w,^\p{Greek}", "-o", "o")]
    [DataRow("merge-fields", "-a", "sum", "-c", @"[[:digit:]]")]
    [DataRow("stats1", "-a", "sum", "--fr", @"^\w")]
    [DataRow("stats1", "-a", "sum", "--fx", @"""^\p{Lu}""i")]
    [DataRow("sub", "-r", "-f", @"^\w+$", @"\d", "<\\0>")]
    [DataRow("nest", "--evar", ";", "-f", "abc")]
    public async Task Verb_FieldNamePattern_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, Names, arguments)).ExitCode);

    [TestMethod]
    [DataRow("cut", "-r", "-f", "(?=a)")]
    [DataRow("having-fields", "--any-matching", "a**")]
    [DataRow("rename", "-r", @"(a)\1,x")]
    [DataRow("rename", "-g", "x{1001},x")]
    [DataRow("reshape", "-r", "[[:foo:]]", "-o", "k,v")]
    [DataRow("merge-fields", "-a", "sum", "-f", "(?!a)", "-o", "o")]
    [DataRow("stats1", "-a", "sum", "--fr", @"\p{Old_Italic}")]
    [DataRow("stats1", "-a", "sum", "--fr", "x{1001}")]
    [DataRow("stats1", "-a", "sum", "--fr", "[[:foo:]]")]
    public async Task Verb_PatternGoRefuses_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, Names, arguments)).ExitCode);

    [TestMethod]
    [DataRow("--ifs-regex", @"\p{Greek}")]
    [DataRow("--ifs-regex", @"\d")]
    [DataRow("--ifs-regex", @"(?U)[[:alpha:]]+")]
    [DataRow("--ifs-regex", "([,;])+")]
    [DataRow("--ips-regex", @"\W")]
    [DataRow("--ips-regex", @"\Q=\E")]
    public async Task Separator_Pattern_MatchesMlr(string option, string pattern) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, "a=1αb=\u06632,;c=3\n", "--idkvp", "--ojson", option, pattern, "cat")).ExitCode);
}
