using System.Text.RegularExpressions;

namespace Snip.RustRegex;

/// <summary>How an expression that ignores case is written so that it finds what the regex crate finds.</summary>
[TestClass]
public sealed class CaseFoldingRewriterTests
{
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
    [DataRow("\\uD801\\uDC00", "\\uD801[\\uDC00\\uDC28]")]
    [DataRow("(?:\\uD801\\uDC28)+", "(?:\\uD801[\\uDC00\\uDC28])+")]
    [DataRow("\\uD83D\\uDE00a", "\\uD83D[\\uDE00][\\u0041\\u0061]")]
    [DataRow("\\uD801a\\uDC00\\.", "\\uD801[\\u0041\\u0061]\\uDC00\\.")]
    [DataRow("\\uD801", "\\uD801")]
    public void Rewrite_FoldingPairs_WritesAllFormsOfALetterPastUffff(string expression, string expected) =>
        Assert.AreEqual(expected, CaseFoldingRewriter.Rewrite(expression, RegexOptions.IgnoreCase, foldsPairs: true));

    [TestMethod]
    public void Rewrite_NegatedPropertyInAClass_LeavesOutTheFormsOfItsLetters()
    {
        Regex letters = new(CaseFoldingRewriter.Rewrite("[\\P{Lu}]", RegexOptions.IgnoreCase));

        Assert.IsFalse(letters.IsMatch("sS\u017F"));
        Assert.IsTrue(letters.IsMatch("1"));
        Assert.IsTrue(letters.IsMatch("\u0138"));
    }
}
