namespace Snip.Ripgrep.Matcher;

[TestClass]
public sealed class ExpressionRewriterTests
{
    [TestMethod]
    [DataRow("[\\w]", "[a-zA-Z0-9_]")]
    [DataRow("[\\W]", "[\\W]")]
    [DataRow("[^]a]", "[^]a]")]
    [DataRow("[a", "[a")]
    [DataRow("[", "[")]
    [DataRow("[^", "[^")]
    [DataRow("a\\", "a\\")]
    [DataRow("\\B", "(?:(?<=[a-zA-Z0-9_])(?=[a-zA-Z0-9_])|(?<![a-zA-Z0-9_])(?![a-zA-Z0-9_]))")]
    [DataRow("\\D\\s\\S\\W", "[^0-9][\\t\\n\\v\\f\\r ][^\\t\\n\\v\\f\\r ][^a-zA-Z0-9_]")]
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
    public void Rewrite_UnicodeLineFeed_LeavesExpressionAlone()
    {
        ExpressionRewriter rewriter = new(LineTerminator.LineFeed, dotAll: false, ascii: false);

        string rewritten = rewriter.Rewrite("^\\w.[\\w^$.]$");

        Assert.AreEqual("^\\w.[\\w^$.]$", rewritten);
    }
}
