namespace Snip.Jq.Builtins.Strings.UnitTests.Oniguruma;

/// <summary>
/// Oniguruma pattern syntax as jq-1.8.2 compiles it (Perl_NG), translated to .NET. Each answer measured from the
/// pinned binary as <c>[match(RE;"g")] | map([.offset,.length,.string,(.captures|map(.name))])</c>.
/// </summary>
[TestClass]
public sealed class JqOnigurumaPatternTests
{
    [TestMethod]
    [DataRow("a\nb", "(?m)a$", "[[0,1,\"a\",[]]]")]
    [DataRow("a\nb", "(?m)^b", "[[2,1,\"b\",[]]]")]
    [DataRow("a\nb", "(?s)a.b", "[[0,3,\"a\\nb\",[]]]")]
    [DataRow("a\nb", "(?m:a.b)", "[]")]
    [DataRow("aB", "a(?i)b", "[[0,2,\"aB\",[]]]")]
    [DataRow("aB", "a(?i:b)", "[[0,2,\"aB\",[]]]")]
    [DataRow("aB", "(?i:a)(?-i)B", "[[0,2,\"aB\",[]]]")]
    [DataRow("aB", "((?i)a)b", "[]")]
    [DataRow("ab", "(?x) a b", "[[0,2,\"ab\",[]]]")]
    [DataRow("ab", "(?x) a (?-x) b", "[]")]
    [DataRow("ab", "(?x: a ) b", "[]")]
    [DataRow("a b", "(?ix: A ) b", "[[0,3,\"a b\",[]]]")]
    [DataRow("a b", "(?x-i)a\\ b", "[[0,3,\"a b\",[]]]")]
    [DataRow("a#", "a#", "[[0,2,\"a#\",[]]]")]
    [DataRow("ab", "(?#x)a", "[[0,1,\"a\",[]]]")]
    public void Translate_InlineOptionsAndComments_MatchesJq(string text, string pattern, string expected)
    {
        Assert.AreEqual(expected, PatternRunner.Matches(text, pattern));
    }

    [TestMethod]
    [DataRow("ab", "(?'n'a)", "[[0,1,\"a\",[\"n\"]]]")]
    [DataRow("ab", "(?<n_1>a)", "[[0,1,\"a\",[\"n_1\"]]]")]
    [DataRow("aa", "(?<n>a)\\k<n>", "[[0,2,\"aa\",[\"n\"]]]")]
    [DataRow("aa", "(?<n>a)\\k'n'", "[[0,2,\"aa\",[\"n\"]]]")]
    [DataRow("abab", "(a)(?<n>b)\\1\\2", "[[0,4,\"abab\",[null,\"n\"]]]")]
    [DataRow("abab", "(a)(b)\\k<1>", "[[0,3,\"aba\",[null,null]]]")]
    [DataRow("ab", "(a)(?(1)b|c)", "[[0,2,\"ab\",[null]]]")]
    [DataRow("c", "(a)?(?(1)b|c)", "[[0,1,\"c\",[null]]]")]
    [DataRow("ab", "(?<n>a)(?(<n>)b|c)", "[[0,2,\"ab\",[\"n\"]]]")]
    [DataRow("aa", "(a)\\1", "[[0,2,\"aa\",[null]]]")]
    [DataRow("\n", "\\12", "[[0,1,\"\\n\",[]]]")]
    [DataRow("a8", "\\18", "[]")]
    [DataRow("ab", "(?!b).", "[[0,1,\"a\",[]]]")]
    [DataRow("ab", "(?<!a).", "[[0,1,\"a\",[]]]")]
    [DataRow("ab", "(?<=a+)b", "[[1,1,\"b\",[]]]")]
    [DataRow("abab", "(?:ab)+", "[[0,4,\"abab\",[]]]")]
    [DataRow("ab", "(?>a)b", "[[0,2,\"ab\",[]]]")]
    [DataRow("k", "\\k", "[[0,1,\"k\",[]]]")]
    public void Translate_Groups_MatchesJq(string text, string pattern, string expected)
    {
        Assert.AreEqual(expected, PatternRunner.Matches(text, pattern));
    }

    [TestMethod]
    [DataRow("aaa", "a{,2}", "[]")]
    [DataRow("aaa", "a{2}+", "[[0,2,\"aa\",[]]]")]
    [DataRow("aaa", "a{1,2}+", "[[0,2,\"aa\",[]],[2,1,\"a\",[]]]")]
    [DataRow("aaa", "a*+a", "[]")]
    [DataRow("a", "x++", "[]")]
    [DataRow("a", "x?+", "[[0,0,\"\",[]],[1,0,\"\",[]]]")]
    [DataRow("aaa", "a{1,2}{2}", "[[0,3,\"aaa\",[]]]")]
    [DataRow("aaa", "a?*", "[[0,3,\"aaa\",[]],[3,0,\"\",[]]]")]
    [DataRow("a", "a**", "[[0,1,\"a\",[]],[1,0,\"\",[]]]")]
    [DataRow("ab", "a{1,2}?b", "[[0,2,\"ab\",[]]]")]
    [DataRow("ab", "a{1,}", "[[0,1,\"a\",[]]]")]
    [DataRow("a{", "a{", "[[0,2,\"a{\",[]]]")]
    [DataRow("}", "}", "[[0,1,\"}\",[]]]")]
    [DataRow("😀😀", "😀+", "[[0,2,\"😀😀\",[]]]")]
    [DataRow("a{1", "a{1", "[[0,3,\"a{1\",[]]]")]
    [DataRow("a{1,2", "a{1,2", "[[0,5,\"a{1,2\",[]]]")]
    public void Translate_Quantifiers_MatchesJq(string text, string pattern, string expected)
    {
        Assert.AreEqual(expected, PatternRunner.Matches(text, pattern));
    }

    [TestMethod]
    [DataRow("☺", "", "[[0,0,\"\",[]],[1,0,\"\",[]],[1,0,\"\",[]],[1,0,\"\",[]]]")]
    [DataRow("a", "\\x{D800}", "[]")]
    [DataRow("x{zz}", "^\\x{zz}$", "[[0,5,\"x{zz}\",[]]]")]
    [DataRow("a", "[\\x{zz}]", "[]")]
    [DataRow("a", "[\\x{110000}a]", "[[0,1,\"a\",[]]]")]
    [DataRow("\u00008", "^\\08$", "[[0,2,\"\\u00008\",[]]]")]
    [DataRow("a", "[\\p{Alpha}]", "[[0,1,\"a\",[]]]")]
    [DataRow("a", "\\p{lu}", "[]")]
    [DataRow("A", "\\p{ L u }", "[[0,1,\"A\",[]]]")]
    [DataRow("A", "\\p{L_u}", "[[0,1,\"A\",[]]]")]
    [DataRow("A", "\\p{L-u}", "[[0,1,\"A\",[]]]")]
    public void Translate_CodePointsAndPropertyNames_MatchesJq(string text, string pattern, string expected)
    {
        Assert.AreEqual(expected, PatternRunner.Matches(text, pattern));
    }

    [TestMethod]
    [DataRow("hv", "\\h\\v", "[[0,2,\"hv\",[]]]")]
    [DataRow("\0", "^\\x$", "[[0,1,\"\\u0000\",[]]]")]
    [DataRow("\0", "\\0", "[[0,1,\"\\u0000\",[]]]")]
    [DataRow("\u0001", "\\x1", "[[0,1,\"\\u0001\",[]]]")]
    [DataRow("a", "\\141", "[[0,1,\"a\",[]]]")]
    [DataRow("☺", "\\x{263a}", "[[0,1,\"☺\",[]]]")]
    [DataRow("😀", "\\x{1F600}", "[[0,1,\"😀\",[]]]")]
    [DataRow("a", "\\x{110000}", "[]")]

    [DataRow("u263a", "\\u263a", "[[0,5,\"u263a\",[]]]")]
    [DataRow("\u0001", "\\cA", "[[0,1,\"\\u0001\",[]]]")]
    [DataRow("a.b", "\\Qa.\\Eb", "[[0,3,\"a.b\",[]]]")]
    [DataRow("a.b", "\\Qa.b", "[[0,3,\"a.b\",[]]]")]
    [DataRow("$", "\\Q$", "[[0,1,\"$\",[]]]")]
    [DataRow("a\r\nb", "\\R", "[[1,2,\"\\r\\n\",[]]]")]
    [DataRow("ab", "\\N", "[[0,1,\"a\",[]],[1,1,\"b\",[]]]")]
    [DataRow("ab", "\\O", "[[0,1,\"a\",[]],[1,1,\"b\",[]]]")]
    [DataRow("e\u0301x", "\\X", "[[0,2,\"e\u0301\",[]],[2,1,\"x\",[]]]")]
    [DataRow("a_b", "\\_", "[[1,1,\"_\",[]]]")]
    [DataRow("a-b", "\\-", "[[1,1,\"-\",[]]]")]
    [DataRow("aé", "\\é", "[[1,1,\"é\",[]]]")]
    [DataRow("a b", "a\\sb", "[[0,3,\"a b\",[]]]")]
    public void Translate_Escapes_MatchesJq(string text, string pattern, string expected)
    {
        Assert.AreEqual(expected, PatternRunner.Matches(text, pattern));
    }

    [TestMethod]
    [DataRow("a", "\\p{L}", "[[0,1,\"a\",[]]]")]
    [DataRow("a", "\\p{^L}", "[]")]
    [DataRow("aB", "\\p{^Lu}", "[[0,1,\"a\",[]]]")]
    [DataRow("a", "\\p{Alpha}", "[[0,1,\"a\",[]]]")]
    [DataRow("a1", "\\P{Alpha}", "[[1,1,\"1\",[]]]")]
    [DataRow("a1", "[\\P{L}]", "[[1,1,\"1\",[]]]")]
    [DataRow("a1", "[\\p{Lu}a]", "[[0,1,\"a\",[]]]")]
    [DataRow("a", "[\\p{L}]", "[[0,1,\"a\",[]]]")]
    [DataRow("ab", "\\p{Any}", "[[0,1,\"a\",[]],[1,1,\"b\",[]]]")]
    [DataRow("a", "\\pL", "[]")]
    public void Translate_Properties_MatchesJq(string text, string pattern, string expected)
    {
        Assert.AreEqual(expected, PatternRunner.Matches(text, pattern));
    }

    [TestMethod]
    [DataRow("a]", "[]a]", "[[0,1,\"a\",[]],[1,1,\"]\",[]]]")]
    [DataRow("a", "[a[b]]", "[]")]
    [DataRow("-", "[a-]", "[[0,1,\"-\",[]]]")]
    [DataRow("a", "[\\x{61}-\\x{62}]", "[[0,1,\"a\",[]]]")]
    [DataRow("A", "[\\101]", "[[0,1,\"A\",[]]]")]
    [DataRow("\b", "[\\b]", "[[0,1,\"\\b\",[]]]")]
    [DataRow("5", "[\\d]", "[[0,1,\"5\",[]]]")]
    [DataRow("a", "[\\h]", "[]")]
    [DataRow("p", "[\\p]", "[[0,1,\"p\",[]]]")]
    [DataRow("a\n", "[[:space:]]", "[[1,1,\"\\n\",[]]]")]
    [DataRow("xé٣ ", "[[:alpha:]]+", "[[0,2,\"xé\",[]]]")]
    [DataRow("$+", "[[:punct:]]+", "[[0,2,\"$+\",[]]]")]
    [DataRow("a_", "[[:word:]]+", "[[0,2,\"a_\",[]]]")]
    [DataRow("\t ", "[[:blank:]]+", "[[0,2,\"\\t \",[]]]")]
    [DataRow("aZ", "[[:lower:][:upper:]]+", "[[0,2,\"aZ\",[]]]")]
    [DataRow("fF9g", "[[:xdigit:]]+", "[[0,3,\"fF9\",[]]]")]
    [DataRow("\u0001", "[[:cntrl:]]", "[[0,1,\"\\u0001\",[]]]")]
    [DataRow("a", "[[:print:][:graph:][:alnum:][:digit:][:ascii:]]", "[[0,1,\"a\",[]]]")]
    [DataRow("é٣ ", "[[:^alpha:]]", "[[1,1,\"٣\",[]],[2,1,\" \",[]]]")]
    [DataRow("a", "[^[:^alpha:]]", "[[0,1,\"a\",[]]]")]
    [DataRow(":a", "[:a]", "[[0,1,\":\",[]],[1,1,\"a\",[]]]")]
    [DataRow("[", "[[:a]", "[[0,1,\"[\",[]]]")]
    public void Translate_Classes_MatchesJq(string text, string pattern, string expected)
    {
        Assert.AreEqual(expected, PatternRunner.Matches(text, pattern));
    }

    [TestMethod]
    [DataRow("aa 12-x, ab--cd", "[^a-z]+\\b-", "[[2,4,\" 12-\",[]]]")]
    [DataRow("aa 12-x, ab--cd", "(?<n>[^0-9]+?)\\b ", "[[0,3,\"aa \",[\"n\"]]]")]
    [DataRow("aa 12-x, ab--cd", "\\D+\\B.", "[[0,2,\"aa\",[]],[5,10,\"-x, ab--cd\",[]]]")]
    [DataRow("aa 12-x, ab--cd", "(?<=[^a-z]\\b)-", "[[5,1,\"-\",[]]]")]
    [DataRow("ab---cd", "-+\\B", "[[2,2,\"--\",[]]]")]
    [DataRow("ab---cd", "(?>-+)\\B", "[]")]
    [DataRow("ab---cd", "-++\\B", "[]")]
    [DataRow("K-k 1--", "(?i)[^k]+\\b-", "[[3,3,\" 1-\",[]]]")]
    [DataRow("ab---cd", "-+\\B)", "E:Regex failure: unmatched close parenthesis")]
    public void Translate_RepetitionBeforeAWordBoundary_MatchesJq(string text, string pattern, string expected)
    {
        Assert.AreEqual(expected, PatternRunner.Matches(text, pattern));
    }
}
