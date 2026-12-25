using System.Text.RegularExpressions;

namespace Snip.Ripgrep.Matcher;

/// <summary>The texts found are those rg 16.0.0 finds, measured with it.</summary>
[TestClass]
public sealed class CaseFoldingRewriterTests
{
    private const string Letters = "k K \u212A s S \u017F \u03C3 \u03C2 \u03A3 \u01C5 \u01C6 \u0138 \u0345 1";

    [TestMethod]
    [DataRow("a1", "[\\u0041\\u0061]1")]
    [DataRow("\\u0073", "[\\u0053\\u0073\\u017F]")]
    [DataRow("\\u0031", "\\u0031")]
    [DataRow("\\w\\.\\n.", "\\w\\.\\n.")]
    [DataRow("^a$", "^[\\u0041\\u0061]$")]
    [DataRow("[a-c]", "[a-c\\u0041\\u0042\\u0043]")]
    [DataRow("[^a]", "[^a\\u0041]")]
    [DataRow("[0-9\\]]", "[0-9\\]]")]
    [DataRow("[\\w-[a]]", "[\\w-[a\\u0041]]")]
    [DataRow("[^a-[b]]", "[^a\\u0041-[b\\u0042]]")]
    [DataRow("(?-i)a(?i)a", "a[\\u0041\\u0061]")]
    [DataRow("(?-i:a)a", "(?:a)[\\u0041\\u0061]")]
    [DataRow("(?s-i:a)(?i-s:a)", "(?s:a)(?-s:[\\u0041\\u0061])")]
    [DataRow("(?si)a", "(?s)[\\u0041\\u0061]")]
    [DataRow("(?<a>a)(?:b)", "(?<a>[\\u0041\\u0061])(?:[\\u0042\\u0062])")]
    [DataRow("(?x)a b # a\n(?-x:a)", "(?x)[\\u0041\\u0061] [\\u0042\\u0062] # a\n(?-x:[\\u0041\\u0061])")]
    [DataRow("\\uD801\\uDC00", "\\uD801\\uDC00")]
    [DataRow("\\p{Nd}\\P{Nd}[\\P{Nd}]", "[\\p{Nd}][^\\p{Nd}][\\P{Nd}]")]
    public void Rewrite_IgnoreCase_WritesAllFormsOfEachLetter(string expression, string expected) =>
        Assert.AreEqual(expected, CaseFoldingRewriter.Rewrite(expression, RegexOptions.IgnoreCase));

    [TestMethod]
    [DataRow("a(?s)b", "a(?s)b")]
    [DataRow("a(?i)b", "a[\\u0042\\u0062]")]
    [DataRow("a(?i:b)a", "a(?:[\\u0042\\u0062])a")]
    public void Rewrite_NoOption_FoldsOnlyWhereTheExpressionSaysSo(string expression, string expected) =>
        Assert.AreEqual(expected, CaseFoldingRewriter.Rewrite(expression, RegexOptions.None));

    [TestMethod]
    [DataRow("s", "sS\u017F")]
    [DataRow("\\x{17f}", "sS\u017F")]
    [DataRow("\u03C2", "\u03C3\u03C2\u03A3")]
    [DataRow("[j-l]", "kK\u212A")]
    [DataRow("[^j-l\\s]", "sS\u017F\u03C3\u03C2\u03A3\u01C5\u01C6\u0138\u03451")]
    [DataRow("[^[^\u03C3]]", "\u03C3\u03C2\u03A3")]
    [DataRow("\\p{Lu}", "kK\u212AsS\u017F\u03C3\u03C2\u03A3\u01C5\u01C6\u0345")]
    [DataRow("[^\\p{Lu}\\s]", "\u01381")]
    [DataRow("[^\\P{Lu}k]", "sS\u017F\u03C3\u03C2\u03A3\u01C5\u01C6\u0345")]
    [DataRow("\\p{Lt}", "\u01C5\u01C6")]
    [DataRow("[[:upper:]]", "kK\u212AsS\u017F")]
    [DataRow("(?-i)s", "s")]
    [DataRow("(?-i:s)|k", "kK\u212As")]
    [DataRow("(?:s|)+", "sS\u017F")]
    public void FindMatches_Insensitive_FindsWhatRgFinds(string pattern, string expected)
    {
        IReadOnlyList<MatchSpan> matches = RipgrepMatcher.Build(new MatcherOptions { Patterns = [pattern], Case = CaseMode.Insensitive }).FindMatches(Letters);

        Assert.AreEqual(expected, string.Concat(matches.Select(match => Letters.Substring(match.Index, match.Length))));
    }
}
