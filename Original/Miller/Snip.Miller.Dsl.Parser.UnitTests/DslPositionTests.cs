namespace Snip.Miller.Dsl.Parser;

/// <summary>
/// Where nodes start. Each expected line and column is what mlr 6.24.0 printed in
/// <c>conditional expression did not evaluate to boolean at DSL expression line L column C</c>
/// for the same program, whose condition is the node checked here.
/// </summary>
[TestClass]
public sealed class DslPositionTests
{
    [TestMethod]
    [DataRow("if (1) {}", 1, 5)]
    [DataRow("if (1 + 2) {}", 1, 7)]
    [DataRow("if ((1)) {}", 1, 6)]
    [DataRow("if ( ( 1 ) ) {}", 1, 8)]
    [DataRow("if (-1) {}", 1, 5)]
    [DataRow("if (1 ?? 2) {}", 1, 7)]
    [DataRow("if (2 ** 3) {}", 1, 7)]
    [DataRow("if (1 . 2) {}", 1, 7)]
    [DataRow("if (true ? 1 : 3) {}", 1, 10)]
    [DataRow("if (strlen(\"a\")) {}", 1, 5)]
    [DataRow("if (ENV[\"HOME\"]) {}", 1, 5)]
    [DataRow("if (ENV.HOME) {}", 1, 5)]
    [DataRow("if (\"abc\"i) {}", 1, 5)]
    [DataRow("if (${a}) {}", 1, 5)]
    [DataRow("if ($*) {}", 1, 5)]
    [DataRow("func f(x) { return x } if (f(1)) {}", 1, 28)]
    [DataRow("\tif (1) {}", 1, 6)]
    [DataRow("\r\nif (1) {}", 2, 5)]
    [DataRow("\r\n\r\n if (1) {}", 3, 6)]
    [DataRow("# comment \u00e9\n  if (1) {}", 2, 7)]
    [DataRow("$x = 1;\n\n\n\n\n\n\n\n\n\n if (1) {}", 11, 6)]
    [DataRow("$x=\"\u00e9\u00e9\"; if (1) {}", 1, 16)]
    [DataRow("$x=\"\u20ac\"; if (1) {}", 1, 15)]
    [DataRow("$y = \"\u00e9\u20ac\"; if (1) {}", 1, 19)]
    [DataRow("$y = ${\U0001F600}; if (1) {}", 1, 19)]
    public void IfCondition_StartsWhereMlrSaysItDoes(string program, int expectedLine, int expectedColumn)
    {
        DslNode condition = DslParser.Parse(program).Children.Single(statement => statement.NodeType == "IfChain").Children[0].Children[0];

        Assert.AreEqual((expectedLine, expectedColumn), (condition.Line, condition.Column), program);
    }

    [TestMethod]
    [DataRow("if ([1]) {}")]
    [DataRow("if ({}) {}")]
    [DataRow("if ($*[\"a\"]) {}")]
    [DataRow("if ($[[1]]) {}")]
    [DataRow("if (\"abc\"[1:2]) {}")]
    [DataRow("if ($[\"a\"]) {}")]
    [DataRow("if (@[\"x\"]) {}")]
    [DataRow("\n\nif ([1]) {}")]
    public void IfCondition_WithATokenMillerMakesUp_StartsAtLineOneColumnOne(string program)
    {
        DslNode condition = DslParser.Parse(program).Children.Single().Children[0].Children[0];

        Assert.AreEqual((1, 1), (condition.Line, condition.Column), program);
    }

    [TestMethod]
    public void PatternActionAndLoopConditions_StartWhereMlrSaysTheyDo()
    {
        DslNode root = DslParser.Parse("1 + 1 {} for (int i = 0; 1 < 0; i += 1) {} while (false) { } do { } while (1)");

        Assert.AreEqual((1, 3), (root.Children[0].Children[0].Line, root.Children[0].Children[0].Column));
        DslNode continuation = root.Children[1].Children[1].Children[0].Children[0];
        Assert.AreEqual((1, 28), (continuation.Line, continuation.Column));
        Assert.AreEqual((1, 51), (root.Children[2].Children[0].Line, root.Children[2].Children[0].Column));
        Assert.AreEqual((1, 76), (root.Children[3].Children[1].Line, root.Children[3].Children[1].Column));
    }

    [TestMethod]
    public void CallsiteAndOutputStatement_StartAtTheirNameOrKeyword()
    {
        DslNode root = DslParser.Parse("subr s() {}\n  call s(); print 1");

        DslNode callsite = root.Children[1];
        DslNode print = root.Children[2];
        Assert.AreEqual(("SubroutineCallsite", 2, 8), (callsite.NodeType, callsite.Line, callsite.Column));
        Assert.AreEqual(("PrintStatement", 2, 13), (print.NodeType, print.Line, print.Column));
    }

    [TestMethod]
    public void Lexer_EndOfInput_IsPlacedAfterTheLastCharacter()
    {
        DslToken token = new DslLexer("#").Next();

        Assert.AreEqual(new DslToken("EOF", string.Empty, 1, 2), token);
    }

    [TestMethod]
    public void Lexer_UnreadableInput_IsPlacedWhereItStarts()
    {
        DslLexer lexer = new("$x\n `");
        lexer.Next();

        Assert.AreEqual(new DslToken(DslToken.LexerErrorType, "`", 2, 2), lexer.Next());
    }

    /// <summary>mlr's lexer reads such a byte as U+FFFD, one column wide.</summary>
    [TestMethod]
    public void Next_ByteThatIsNotUtf8_IsReplacedInTheTokenAndCountsOneColumn()
    {
        DslLexer lexer = new("\"\udcff\udc80\U0001F480\" 1");

        Assert.AreEqual(new DslToken("string_literal", "\"\uFFFD\uFFFD\U0001F480\"", 1, 1), lexer.Next());
        Assert.AreEqual(new DslToken("int_literal", "1", 1, 10), lexer.Next());
    }
}
