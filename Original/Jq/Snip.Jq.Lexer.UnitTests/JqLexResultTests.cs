namespace Snip.Jq.Lexer;

[TestClass]
public sealed class JqLexResultTests
{
    [TestMethod]
    public void LexicalError_ValidProgram_IsNull()
    {
        JqLexResult result = JqLexer.Tokenize(".a | \"x\\n\\(1)\"");

        Assert.IsNull(result.LexicalError);
        Assert.IsFalse(result.EndsInsideString);
    }

    [TestMethod]
    public void LexicalError_InvalidCharacter_IsPositionedAtTheCharacter()
    {
        JqLexResult result = JqLexer.Tokenize("1 +\n  ~");

        Assert.AreEqual(
            new JqLexicalError("syntax error, unexpected INVALID_CHARACTER", 6, 7, new JqSourceLocation(2, 3)),
            result.LexicalError);
    }

    [TestMethod]
    public void LexicalError_InvalidCharacterAfterMultiByteText_CountsColumnsInBytes()
    {
        JqLexResult result = JqLexer.Tokenize("\"é\" ~");

        Assert.AreEqual(new JqSourceLocation(1, 6), result.LexicalError?.Location);
    }

    [TestMethod]
    public void LexicalError_UnterminatedString_IsAtTheLastToken()
    {
        JqLexResult result = JqLexer.Tokenize("\"abc");

        Assert.IsTrue(result.EndsInsideString);
        Assert.AreEqual(
            new JqLexicalError("syntax error, unexpected end of file", 1, 4, new JqSourceLocation(1, 2)),
            result.LexicalError);
    }

    [TestMethod]
    public void LexicalError_UnterminatedInterpolation_IsAnUnterminatedString()
    {
        JqLexResult result = JqLexer.Tokenize("\"a\\(1");

        Assert.IsTrue(result.EndsInsideString);
        Assert.AreEqual(
            new JqLexicalError("syntax error, unexpected end of file", 4, 5, new JqSourceLocation(1, 5)),
            result.LexicalError);
    }

    [TestMethod]
    public void LexicalError_UnclosedParenthesis_IsNotLexical()
    {
        JqLexResult result = JqLexer.Tokenize("(1");

        Assert.IsNull(result.LexicalError);
    }

    [TestMethod]
    public void LexicalError_InvalidEscape_IsAtTheEscapeRun()
    {
        JqLexResult result = JqLexer.Tokenize("\"ab\\qcd\"");

        Assert.AreEqual(
            new JqLexicalError(
                "Invalid escape at line 1, column 4 (while parsing '\"\\q\"')", 3, 5, new JqSourceLocation(1, 4)),
            result.LexicalError);
    }

    [TestMethod]
    public void LexicalError_SeveralErrors_IsTheFirst()
    {
        JqLexResult result = JqLexer.Tokenize("1 ` \"abc");

        Assert.AreEqual(2, result.LexicalError?.Start);
    }

    [TestMethod]
    public void Locate_OffsetOnSecondLine_GivesLineAndColumn()
    {
        JqLexResult result = JqLexer.Tokenize("1\r\n ~");

        Assert.AreEqual(new JqSourceLocation(2, 2), result.Locate(4));
    }

    [TestMethod]
    public void Constructor_NullSource_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new JqLexResult(null!, [], false));
    }

    [TestMethod]
    public void Constructor_NullTokens_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new JqLexResult([], null!, false));
    }
}
