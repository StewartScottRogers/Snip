namespace Snip.Miller.Dsl.Parser;

[TestClass]
public sealed class DslParserTests
{
    public static IEnumerable<object[]> TreeCases => MeasuredCases.Read("TreeCases.txt");

    public static IEnumerable<object[]> ErrorCases => MeasuredCases.Read("ErrorCases.txt");

    [TestMethod]
    [DynamicData(nameof(TreeCases))]
    public void Parse_MeasuredProgram_GivesTheTreeMlrPutVPrints(string program, string expectedTree)
    {
        DslNode root = DslParser.Parse(program);

        Assert.AreEqual(expectedTree + "\n", DslSyntaxTreePrinter.Print(root), program);
    }

    [TestMethod]
    [DynamicData(nameof(ErrorCases))]
    public void Parse_MeasuredBadProgram_ThrowsMlrsTwoLineMessage(string program, string expectedErrorLine)
    {
        DslParseException exception = Assert.ThrowsExactly<DslParseException>(() => DslParser.Parse(program));

        Assert.AreEqual("mlr: cannot parse DSL expression.\n" + expectedErrorLine + "\n", exception.Message, program);
        Assert.AreEqual(expectedErrorLine, exception.ErrorLine);
    }

    [TestMethod]
    public void Parse_CommentEndsAtNewline_NextLineIsANewStatementNeedingASemicolon()
    {
        DslParseException exception = Assert.ThrowsExactly<DslParseException>(() => DslParser.Parse("x = 1 # c\n$y = 2"));

        Assert.AreEqual("mlr: parse error: unexpected field_name (\"$y\")", exception.ErrorLine);
    }

    [TestMethod]
    public void Parse_CommentsAndWindowsLineEnds_AreSkipped()
    {
        DslNode root = DslParser.Parse("# first\r\n$x = 1; # second\r\n$y = 2\r\n# last");

        Assert.HasCount(2, root.Children);
        Assert.AreEqual("$y", root.Children[1].Children[0].TokenText);
    }

    [TestMethod]
    public void Parse_EmptyProgram_GivesAnEmptyStatementBlock()
    {
        DslNode root = DslParser.Parse(string.Empty);

        Assert.AreEqual("StatementBlock", root.NodeType);
        Assert.IsEmpty(root.Children);
    }

    [TestMethod]
    [DataRow("\0", "\\x00")]
    [DataRow("\u0001", "\\x01")]
    [DataRow("\a", "\\a")]
    [DataRow("\b", "\\b")]
    [DataRow("\v", "\\v")]
    [DataRow("\f", "\\f")]
    [DataRow("\u000e", "\\x0e")]
    [DataRow("\u001b", "\\x1b")]
    [DataRow("\u001f", "\\x1f")]
    [DataRow("\u007f", "\\x7f")]
    [DataRow("\u0080", "\\u0080")]
    [DataRow("\u009f", "\\u009f")]
    [DataRow("\\", "\\\\")]
    [DataRow("'", "\\'")]
    [DataRow("\"", "\"")]
    [DataRow("`", "`")]
    public void Parse_CharacterNoTokenStartsWith_ThrowsLexerErrorQuotingItAsMlr(string character, string quoted)
    {
        DslParseException exception = Assert.ThrowsExactly<DslParseException>(() => DslParser.Parse($"end{{print 1 {character} 2}}"));

        Assert.AreEqual($"mlr: lexer error: lexer: unrecognized input '{quoted}'", exception.ErrorLine);
    }

    [TestMethod]
    public void Parse_NullProgram_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => DslParser.Parse(null!));
    }
}
