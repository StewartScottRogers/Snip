namespace Snip.Ripgrep.Matcher;

[TestClass]
public sealed class ExpressionRewriterTests
{
    [TestMethod]
    [DataRow("[\\w]", "[a-zA-Z0-9_]")]
    [DataRow("[\\W]", "[\\x00-\\x2F\\x3A-\\x40\\x5B-\\x5E\\x60\\x7B-\\u017E\\u0180-\\u2129\\u212B-\\uFFFF]")]
    [DataRow("[\\D\\S]", "[\\x00-\\x2F\\x3A-\\uFFFF\\x00-\\x08\\x0E-\\x1F\\x21-\\uFFFF]")]
    [DataRow("é\\éa", "(?-i:é)(?-i:\\é)a")]
    [DataRow("ks\\k", "(?:(?!(?-i:[\\u017F\\u212A]))k)(?:(?!(?-i:[\\u017F\\u212A]))s)\\k")]
    [DataRow("[^]a]", "[^]a]")]
    [DataRow("[a", "[a")]
    [DataRow("[", "[")]
    [DataRow("[^", "[^")]
    [DataRow("a\\", "a\\")]
    [DataRow("\\B", "(?:(?<=[a-zA-Z0-9_])(?=[a-zA-Z0-9_])|(?<![a-zA-Z0-9_])(?![a-zA-Z0-9_]))")]
    [DataRow("\\D\\s\\S\\w\\W", "[^0-9][\\t\\n\\v\\f\\r ][^\\t\\n\\v\\f\\r ](?:(?!(?-i:[\\u017F\\u212A]))[a-zA-Z0-9_])(?:(?-i:[\\u017F\\u212A])|[^a-zA-Z0-9_])")]
    [DataRow("[\\d\\s]", "[0-9\\t\\n\\v\\f\\r ]")]
    public void Rewrite_Ascii_SpellsOutPerlClassesAsAscii(string expression, string expected)
    {
        ExpressionRewriter rewriter = new(LineTerminator.LineFeed, dotAll: false, ascii: true);

        string rewritten = rewriter.Rewrite(expression);

        Assert.AreEqual(expected, rewritten);
    }

    [TestMethod]
    [DataRow("a\\bc", "ab", "")]
    [DataRow("\\bé", "aé", "1:é")]
    public void Rewrite_AsciiWordBoundary_SeesOnlyAsciiWordCharacters(string expression, string text, string expected)
    {
        ExpressionRewriter rewriter = new(LineTerminator.LineFeed, dotAll: false, ascii: true);

        System.Text.RegularExpressions.Match match = System.Text.RegularExpressions.Regex.Match(text, rewriter.Rewrite(expression));

        Assert.AreEqual(expected, match.Success ? $"{match.Index}:{match.Value}" : string.Empty);
    }

    [TestMethod]
    [DataRow("(?<ks>a)\\k<ks>")]
    [DataRow("(?'ks'a)")]
    [DataRow("(?s)a(?s-i:b)(?:c)")]
    [DataRow("(?(ks)a|b)")]
    [DataRow("(?#ks)a")]
    [DataRow("\\p{Lsk}\\P{Ks}")]
    [DataRow("\\cK")]
    [DataRow("(?=a)(?<!b)(?>c)")]
    public void Rewrite_AsciiLettersThatAreNoLiterals_AreKept(string expression) =>
        Assert.AreEqual(expression, new ExpressionRewriter(LineTerminator.LineFeed, dotAll: false, ascii: true).Rewrite(expression));

    [TestMethod]
    [DataRow("\\u006B", "(?:(?!(?-i:[\\u017F\\u212A]))\\u006B)")]
    [DataRow("\\x53", "(?:(?!(?-i:[\\u017F\\u212A]))\\x53)")]
    [DataRow("\\u00E9", "(?-i:\\u00E9)")]
    [DataRow("\\u0061", "\\u0061")]
    public void Rewrite_AsciiCodePointEscape_IsHeldAsItsCharacterIs(string expression, string expected) =>
        Assert.AreEqual(expected, new ExpressionRewriter(LineTerminator.LineFeed, dotAll: false, ascii: true).Rewrite(expression));

    [TestMethod]
    public void Rewrite_UnicodeLineFeed_LeavesExpressionAlone()
    {
        ExpressionRewriter rewriter = new(LineTerminator.LineFeed, dotAll: false, ascii: false);

        string rewritten = rewriter.Rewrite("^\\w.[\\w^$.]$");

        Assert.AreEqual("^\\w.[\\w^$.]$", rewritten);
    }
}
