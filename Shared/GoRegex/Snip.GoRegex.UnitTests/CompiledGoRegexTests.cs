using System.Text.RegularExpressions;

namespace Snip.GoRegex;

[TestClass]
public sealed class CompiledGoRegexTests
{
    // Each message measured with gdu 6.0.0 (Go 1.27.4): gdu -npa -I <pattern> t prints "Error: " and this, and exits 1.
    [TestMethod]
    [DataRow("(", "missing closing ): `(`")]
    [DataRow("((a)", "missing closing ): `((a)`")]
    [DataRow("(?P<n>a", "missing closing ): `(?P<n>a`")]
    [DataRow("(?i:a", "missing closing ): `(?i:a`")]
    [DataRow("(?:", "missing closing ): `(?:`")]
    [DataRow(@"(\Q)", @"missing closing ): `(\Q)`")]
    [DataRow(")", "unexpected ): `)`")]
    [DataRow("(a))", "unexpected ): `(a))`")]
    [DataRow("a[b", "missing closing ]: `[b`")]
    [DataRow("[a", "missing closing ]: `[a`")]
    [DataRow("[]", "missing closing ]: `[]`")]
    [DataRow("[", "missing closing ]: `[`")]
    [DataRow("[^", "missing closing ]: `[^`")]
    [DataRow("\\xé1", "invalid escape sequence: `\\xé1`")]
    [DataRow("\\x{é}", "invalid escape sequence: `\\x{é`")]
    [DataRow(@"\0!\1", @"invalid escape sequence: `\1`")]
    [DataRow("[[:alpha:]", "missing closing ]: `[[:alpha:]`")]
    [DataRow(@"a\q", @"invalid escape sequence: `\q`")]
    [DataRow(@"(a)\1", @"invalid escape sequence: `\1`")]
    [DataRow(@"\1", @"invalid escape sequence: `\1`")]
    [DataRow(@"\8", @"invalid escape sequence: `\8`")]
    [DataRow(@"\k<n>", @"invalid escape sequence: `\k`")]
    [DataRow(@"a\Z", @"invalid escape sequence: `\Z`")]
    [DataRow(@"\cA", @"invalid escape sequence: `\c`")]
    [DataRow(@"\G", @"invalid escape sequence: `\G`")]
    [DataRow(@"\C", @"invalid escape sequence: `\C`")]
    [DataRow(@"\X", @"invalid escape sequence: `\X`")]
    [DataRow(@"\e", @"invalid escape sequence: `\e`")]
    [DataRow(@"a\E", @"invalid escape sequence: `\E`")]
    [DataRow("é\\é", "invalid escape sequence: `\\é`")]
    [DataRow(@"[a-\d]", @"invalid escape sequence: `\d`")]
    [DataRow(@"[a-\pL]", @"invalid escape sequence: `\p`")]
    [DataRow(@"[\Q]\E]", @"invalid escape sequence: `\Q`")]
    [DataRow(@"[\b]", @"invalid escape sequence: `\b`")]
    [DataRow(@"\x{110000}", @"invalid escape sequence: `\x{110000`")]
    [DataRow(@"\xZZ", @"invalid escape sequence: `\xZZ`")]
    [DataRow(@"\x{}", @"invalid escape sequence: `\x{}`")]
    [DataRow(@"\x", @"invalid escape sequence: `\x`")]
    [DataRow(@"\xA", @"invalid escape sequence: `\xA`")]
    [DataRow(@"\x{41", @"invalid escape sequence: `\x{41`")]
    [DataRow(@"\x{4G}", @"invalid escape sequence: `\x{4G`")]
    [DataRow(@"a\", "trailing backslash at end of expression: ``")]
    [DataRow("a(?=b)", "invalid or unsupported Perl syntax: `(?=`")]
    [DataRow("a(?!b)", "invalid or unsupported Perl syntax: `(?!`")]
    [DataRow("(?z)a", "invalid or unsupported Perl syntax: `(?z`")]
    [DataRow("(?", "invalid or unsupported Perl syntax: `(?`")]
    [DataRow("(?i", "invalid or unsupported Perl syntax: `(?i`")]
    [DataRow("(?P=n)", "invalid or unsupported Perl syntax: `(?P`")]
    [DataRow("(?P>n)", "invalid or unsupported Perl syntax: `(?P`")]
    [DataRow("(?P<", "invalid or unsupported Perl syntax: `(?P`")]
    [DataRow("(?#c)", "invalid or unsupported Perl syntax: `(?#`")]
    [DataRow("(?>a)", "invalid or unsupported Perl syntax: `(?>`")]
    [DataRow("(?'n'a)", "invalid or unsupported Perl syntax: `(?'`")]
    [DataRow("(?-)", "invalid or unsupported Perl syntax: `(?-)`")]
    [DataRow("(?i-)", "invalid or unsupported Perl syntax: `(?i-)`")]
    [DataRow("(?--i)", "invalid or unsupported Perl syntax: `(?--`")]
    [DataRow("(?<=a)b", "invalid named capture: `(?<=a)b`")]
    [DataRow("(?P<>a)", "invalid named capture: `(?P<>`")]
    [DataRow("(?P<a-b>a)", "invalid named capture: `(?P<a-b>`")]
    [DataRow("(?<a", "invalid named capture: `(?<a`")]
    [DataRow("(?P<a", "invalid named capture: `(?P<a`")]
    [DataRow("a**", "invalid nested repetition operator: `**`")]
    [DataRow("a*+", "invalid nested repetition operator: `*+`")]
    [DataRow("a++", "invalid nested repetition operator: `++`")]
    [DataRow("a??+", "invalid nested repetition operator: `??+`")]
    [DataRow("a{2}{3}", "invalid nested repetition operator: `{2}{3}`")]
    [DataRow("*a", "missing argument to repetition operator: `*`")]
    [DataRow("+", "missing argument to repetition operator: `+`")]
    [DataRow("?a", "missing argument to repetition operator: `?`")]
    [DataRow("a|*", "missing argument to repetition operator: `*`")]
    [DataRow("(*)", "missing argument to repetition operator: `*`")]
    [DataRow("(?i)*", "missing argument to repetition operator: `*`")]
    [DataRow("|*", "missing argument to repetition operator: `*`")]
    [DataRow("x{1001}", "invalid repeat count: `{1001}`")]
    [DataRow("(a{100}){100}", "invalid repeat count: `{100}`")]
    [DataRow("[z-a]", "invalid character class range: `z-a`")]
    [DataRow(@"[\x{10FFFF}-\x{0}]", @"invalid character class range: `\x{10FFFF}-\x{0}`")]
    [DataRow(@"\pX", @"invalid character class range: `\pX`")]
    [DataRow(@"\p{Foo}", @"invalid character class range: `\p{Foo}`")]
    [DataRow(@"[\p{Foo}]", @"invalid character class range: `\p{Foo}`")]
    [DataRow(@"\p", @"invalid character class range: `\p`")]
    [DataRow(@"\p{L", @"invalid character class range: `\p{L`")]
    [DataRow("[[:foo:]]", "invalid character class range: `[:foo:]`")]
    public void Constructor_PatternGoRefuses_GivesGosMessage(string pattern, string expected)
    {
        GoRegexSyntaxException failure = Assert.ThrowsExactly<GoRegexSyntaxException>(() => new CompiledGoRegex(pattern, GoRegexVersion.Go127));

        Assert.AreEqual("error parsing regexp: " + expected, failure.Message);
    }

    // Each accepted by gdu 6.0.0 (exit 0), though several of them .NET reads differently or refuses.
    [TestMethod]
    [DataRow("(?<n>a)")]
    [DataRow("(?P<n>a)")]
    [DataRow("(?P<1>a)")]
    [DataRow("(?P<a_b>a)")]
    [DataRow("(?P<n>a)(?P<n>b)")]
    [DataRow("[]a]")]
    [DataRow("[^]a]")]
    [DataRow("a{,3}")]
    [DataRow("a{")]
    [DataRow("a{1,2")]
    [DataRow("a{x}")]
    [DataRow("a{01}")]
    [DataRow("a{1,x}")]
    [DataRow("a{1")]
    [DataRow("a{1,")]
    [DataRow("(?U)a")]
    [DataRow(@"\Q*\E")]
    [DataRow(@"\b")]
    [DataRow(@"\A")]
    [DataRow(@"\v")]
    [DataRow(@"\0")]
    [DataRow(@"\01")]
    [DataRow(@"\a")]
    [DataRow("[a-]")]
    [DataRow("[-a]")]
    [DataRow("x{0}")]
    [DataRow("x{1000}")]
    [DataRow("(?s-i:a)")]
    [DataRow("(?i-i)")]
    [DataRow(@"\12")]
    [DataRow("(a{10}){100}")]
    [DataRow("((a{1000}){0}){1000}")]
    [DataRow("a(?i)*")]
    [DataRow("^*")]
    [DataRow(@"\b*")]
    [DataRow("()*")]
    [DataRow("a|")]
    [DataRow("(?U)a*")]
    [DataRow(@"\_")]
    [DataRow(@"\-")]
    [DataRow(@"\ ")]
    [DataRow("(?i)(?-i)a")]
    [DataRow("(?is-mU:a)")]
    [DataRow("(?ii)")]
    [DataRow(@"\p{^L}")]
    [DataRow(@"\PL")]
    [DataRow(@"(?i)\p{Lu}")]
    [DataRow("[[:alpha:]]")]
    [DataRow("[[:^alpha:]]")]
    [DataRow(@"[\d-z]")]
    [DataRow(@"\p{LC}")]
    [DataRow(@"\p{Cased_Letter}")]
    [DataRow("[[:x]")]
    public void Constructor_PatternGoAccepts_Compiles(string pattern)
    {
        Assert.AreEqual(pattern, new CompiledGoRegex(pattern, GoRegexVersion.Go127).ToString());
    }

    [TestMethod]
    [DataRow("a.c", "a\U0001F600c", true)]
    [DataRow("a.c", "a\nc", false)]
    [DataRow("(?s)a.c", "a\nc", true)]
    [DataRow("^a$", "a\n", false)]
    [DataRow(@"a\z", "a\n", false)]
    [DataRow(@"\Aa", "ba", false)]
    [DataRow("(?m)^b$", "a\nb\nc", true)]
    [DataRow(@"^\d$", "\u0663", false)]
    [DataRow(@"^\D$", "\u0663", true)]
    [DataRow(@"^\w$", "é", false)]
    [DataRow(@"^\s$", "\v", false)]
    [DataRow(@"^a\b", "aé", true)]
    [DataRow(@"^a\B", "ab", true)]
    [DataRow(@"^a\B", "a-", false)]
    [DataRow("^(?i)k$", "\u212A", true)]
    [DataRow("^(?i)s$", "\u017F", true)]
    [DataRow("^(?i)i$", "\u0131", false)]
    [DataRow("^(?i)[^k]$", "K", false)]
    [DataRow("^(?i:a)b$", "AB", false)]
    [DataRow("^[^a]$", "\U0001F600", true)]
    [DataRow("^[^a][^a]$", "\U0001F600", false)]
    [DataRow("^[\U0001F600-\U0001F602]$", "\U0001F601", true)]
    [DataRow(@"^[\x{10000}-\x{10FFFF}]$", "\U0010FFFF", true)]
    [DataRow(@"^[\x{10000}-\x{10FFFF}]$", "\U00020000", true)]
    [DataRow(@"^\x{1F600}$", "\U0001F600", true)]
    [DataRow(@"^[^\x00-\x{10FFFF}]$", "a", false)]
    [DataRow(@"^\012$", "\n", true)]
    [DataRow(@"^\x41$", "A", true)]
    [DataRow(@"^\Q.*\E$", ".*", true)]
    [DataRow(@"^\Q.*\E$", "ab", false)]
    [DataRow(@"^\Qa.", "a.", true)]
    [DataRow(@"^\p{Lu}$", "a", false)]
    [DataRow(@"^(?i)\p{Lu}$", "a", true)]
    [DataRow(@"^\PL$", "1", true)]
    [DataRow(@"^\p{^L}$", "a", false)]
    [DataRow(@"^\P{^L}$", "a", true)]
    [DataRow(@"^[\p{L}\d]+$", "a1", true)]
    [DataRow("^[[:^alpha:]]$", "1", true)]
    [DataRow("^[[:^alpha:]]$", "a", false)]
    [DataRow(@"^\pN$", "\u0663", true)]
    [DataRow(@"^\p{Any}$", "\U0001F600", true)]
    [DataRow(@"^\p{Assigned}$", "\u0378", false)]
    [DataRow(@"^\p{ASCII}$", "é", false)]
    [DataRow(@"^\p{cntrl}$", "\u0001", true)]
    [DataRow(@"^\p{Uppercase-Letter}$", "A", true)]
    [DataRow(@"^\p{C}$", "\u0378", true)]
    [DataRow("^a{2,3}$", "aaaa", false)]
    [DataRow("^a{2,}$", "aaaa", true)]
    [DataRow("^a{2}$", "aa", true)]
    [DataRow("^a?b+c*$", "bb", true)]
    [DataRow("^(?:a|b)c$", "bc", true)]
    [DataRow("^a{,3}$", "a{,3}", true)]
    [DataRow("^(?P<x>a)(?<y>b)$", "ab", true)]
    [DataRow(@"^\.$", "x", false)]
    [DataRow(@"^\p{Greek}$", "\u03B1", true)]
    [DataRow(@"^\p{Greek}$", "a", false)]
    [DataRow(@"^\P{Greek}$", "a", true)]
    [DataRow(@"^\P{Greek}$", "\u03B1", false)]
    [DataRow(@"^\p{Old_Italic}$", "\U00010300", true)]
    [DataRow(@"^\p{Old_Italic}$", "a", false)]
    [DataRow(@"^\p{^Latin}$", "\u03B1", true)]
    [DataRow(@"^\p{^Latin}$", "a", false)]
    [DataRow(@"^[\p{Han}a]+$", "\u4E2Da", true)]
    [DataRow(@"^[\p{Han}a]$", "\u03B1", false)]
    [DataRow(@"^a\b", "a\U0001F600", true)]
    [DataRow(@"^a\b", "a_", false)]
    [DataRow("^a{1}$", "a", true)]
    [DataRow("^(?:a{0,2}){0,2}$", "aaaa", true)]
    public void IsMatch_Pattern_MatchesAsGoDoes(string pattern, string input, bool expected)
    {
        CompiledGoRegex regex = new(pattern, GoRegexVersion.Go127);

        Assert.AreEqual(expected, regex.IsMatch(input));
    }

    [TestMethod]
    [DataRow("(?U)a+", "a")]
    [DataRow("(?U)a+?", "aaa")]
    [DataRow("a+?", "a")]
    [DataRow("a{1,3}?", "a")]
    public void Match_Greediness_FollowsUAndQuestionMark(string pattern, string expected)
    {
        CompiledGoRegex regex = new(pattern, GoRegexVersion.Go127);

        Assert.AreEqual(expected, regex.Match("aaa").Value);
    }

    // Each measured with mlr 6.24.0 (Go 1.26.10): mlr -n put 'end{print strmatchx(text, pattern)}'. "-" is a group that took no part.
    [TestMethod]
    [DataRow("(a*)+", "aa", "0+2 0+2")]
    [DataRow("(a*)+", "b", "0+0 0+0")]
    [DataRow("(a*)*", "b", "0+0 0+0")]
    [DataRow("(|a)*", "aa", "0+0 0+0")]
    [DataRow("(|a)+", "aa", "0+0 0+0")]
    [DataRow("(a|b*)*", "aab", "0+3 2+1")]
    [DataRow("(?:(a)|b)*", "abab", "0+4 2+1")]
    [DataRow("(a)|(b)", "abc", "0+1 0+1 -")]
    [DataRow(@"\w\b", "aé1", "0+1")]
    [DataRow(@"(?P<n>x)(?P<n>x)|(\d)", "xx1", "0+2 0+1 1+1 -")]
    [DataRow("(?U)(a+)(a*)", "aaa", "0+1 0+1 1+0")]
    [DataRow("(a){2,3}", "aaaa", "0+3 2+1")]
    [DataRow("(a){2,}?", "aaaa", "0+2 1+1")]
    [DataRow("(?:a|ab)(c|bcd)", "abcd", "0+4 1+3")]
    public void Match_Groups_AreGos(string pattern, string text, string expected)
    {
        Match match = new CompiledGoRegex(pattern, GoRegexVersion.Go126).Match(text);

        Assert.AreEqual(expected, string.Join(' ', match.Groups.Values.Select(group => group.Success ? $"{group.Index}+{group.Length}" : "-")));
    }

    [TestMethod]
    [DataRow("a*", "baac", "0+0 1+2 3+0 4+0")]
    [DataRow("", "a\U0001F600b", "0+0 1+0 3+0 4+0")]
    [DataRow("ab", "xabyabz", "1+2 4+2")]
    [DataRow("^a", "aaa", "0+1")]
    [DataRow("(?m)^a", "a\na", "0+1 2+1")]
    [DataRow("(b)c", "abbc", "2+2")]
    public void Matches_Text_GivesEachMatchFromLeftToRight(string pattern, string text, string expected)
    {
        MatchCollection matches = new CompiledGoRegex(pattern, GoRegexVersion.Go126).Matches(text);

        Assert.AreEqual(expected, string.Join(' ', matches.Select(match => $"{match.Index}+{match.Length}")));
    }

    [TestMethod]
    public void Match_LoneSurrogate_ReadsAsTheReplacementCharacter()
    {
        Match match = new CompiledGoRegex("\uFFFD", GoRegexVersion.Go126).Match("a\uD800b");

        Assert.AreEqual((1, 1), (match.Index, match.Length));
    }

    [TestMethod]
    [DataRow("(?P<n>x)|(?P<n>y)", "y", "n", "y")]
    [DataRow("(?P<n>x)(?<m>y)?", "x", "m", "")]
    [DataRow("(x)", "x", "n", "")]
    public void NamedGroupValue_Name_GivesTheFirstGroupThatTookPart(string pattern, string text, string name, string expected)
    {
        CompiledGoRegex regex = new(pattern, GoRegexVersion.Go126);

        Assert.AreEqual(expected, regex.NamedGroupValue(regex.Match(text), name));
    }

    [TestMethod]
    [DataRow("(a*)*b")]
    [DataRow("(?:a|a)*b")]
    [DataRow("(?:a?){500}a{500}b")]
    [DataRow("(?:a|b)*a(?:a|b){900}c")]
    [Timeout(60_000, CooperativeCancellation = true)]
    public void IsMatch_PatternThatBacktracksForEver_IsAnswered(string pattern)
    {
        Assert.IsFalse(new CompiledGoRegex(pattern, GoRegexVersion.Go126).IsMatch(new string('a', 2000)));
    }

    [TestMethod]
    [DataRow("(", 999, "a", ")")]
    [DataRow("(?:", 100_000, "a", ")")]
    [DataRow("()", 100_000, "a", "")]
    [DataRow("(?:a|", 900, "b", ")")]
    [DataRow("(?:a", 500, "a", ")*")]
    public void IsMatch_DeepPatternOnASmallStack_IsAnswered(string open, int depth, string middle, string close)
    {
        string pattern = string.Concat(Enumerable.Repeat(open, depth)) + middle + string.Concat(Enumerable.Repeat(close, depth));
        bool matched = false;
        Thread thread = new(() => matched = new CompiledGoRegex(pattern, GoRegexVersion.Go126).IsMatch(new string('a', 1000)), 256 * 1024);

        thread.Start();
        thread.Join();

        Assert.IsTrue(matched);
    }

    // Each measured with mlr 6.24.0: mlr --ifs-regex <pattern> cat ends with the message and the whole pattern.
    [TestMethod]
    [DataRow("(", 1000, "a", ")", "expression nests too deeply")]
    [DataRow("(?:a", 501, "a", ")*", "expression nests too deeply")]
    [DataRow("((a{100}){10}){1000}|", 1, "a", "", "invalid repeat count")]
    public void Constructor_PatternOverAGoLimit_GivesGosMessage(string open, int depth, string middle, string close, string expected)
    {
        string pattern = string.Concat(Enumerable.Repeat(open, depth)) + middle + string.Concat(Enumerable.Repeat(close, depth));

        GoRegexSyntaxException failure = Assert.ThrowsExactly<GoRegexSyntaxException>(() => new CompiledGoRegex(pattern, GoRegexVersion.Go126));

        Assert.StartsWith("error parsing regexp: " + expected, failure.Message);
    }

    [TestMethod]
    public void Constructor_ProgramOverGosSizeLimit_GivesGosMessage()
    {
        string pattern = $"(?:{new string('x', 4000)}){{1000}}";

        GoRegexSyntaxException failure = Assert.ThrowsExactly<GoRegexSyntaxException>(() => new CompiledGoRegex(pattern, GoRegexVersion.Go126));

        Assert.AreEqual($"error parsing regexp: expression too large: `{pattern}`", failure.Message);
    }

    [TestMethod]
    [DataRow(@"^\p{Greek}$", "α", true)]
    [DataRow(@"^\p{Greek}$", "a", false)]
    [DataRow(@"^\P{Greek}$", "α", false)]
    [DataRow(@"^\P{Greek}$", "a", true)]
    [DataRow(@"^\p{Old_Italic}$", "\U00010300", true)]
    [DataRow(@"^\p{Old_Italic}$", "a", false)]
    [DataRow(@"^\p{^Latin}$", "α", true)]
    [DataRow(@"^\p{^Latin}$", "a", false)]
    [DataRow(@"^[\p{Han}a]$", "\u4E2D", true)]
    [DataRow(@"^[\p{Han}a]$", "a", true)]
    [DataRow(@"^[\p{Han}a]$", "b", false)]
    public void IsMatch_UnicodeScript_MatchesItsCodePoints(string pattern, string text, bool expected)
    {
        Assert.AreEqual(expected, new CompiledGoRegex(pattern, GoRegexVersion.Go127).IsMatch(text));
    }
}
