namespace Snip.Jq.Parser.UnitTests;

/// <summary>
/// What is reported after a program's first error, as the pinned jq-1.8.2 binary reports it (measured with <c>jq -n</c>),
/// each error as <c>message|start|end</c> in bytes.
/// </summary>
[TestClass]
public sealed class JqParserRecoveryTests
{
    private const string UnusualField = "try .[\"field\"] instead of .field for unusually named fields";
    private const string ParenthesizeKey = "May need parentheses around object key expression";

    [TestMethod]
    public void Parse_ErrorsThreeTokensApart_ReportsEach() =>
        AssertErrors(
            "[1 1] | [2 2] | 3 | [4 4]",
            "syntax error, unexpected LITERAL, expecting '|' or ',' or ']'|3|4",
            "syntax error, unexpected LITERAL, expecting '|' or ',' or ']'|11|12",
            "syntax error, unexpected LITERAL, expecting '|' or ',' or ']'|23|24");

    [TestMethod]
    public void Parse_ErrorsWithinThreeTokensOfAnother_ReportsNone()
    {
        AssertErrors("1 | [&&&&]", "syntax error, unexpected INVALID_CHARACTER|5|6");
        AssertErrors("if 1 then & end | & 1 1 1", "syntax error, unexpected INVALID_CHARACTER|10|11", "Possibly unterminated 'if' statement|0|11");
    }

    [TestMethod]
    public void Parse_TokensDroppedAfterAnError_AreInsideTheSpanOfWhatReplacedThem()
    {
        AssertErrors("{a b c d: 1}", "syntax error, unexpected IDENT, expecting '}'|3|4", ParenthesizeKey + "|1|8");
        AssertErrors(". foo bar baz | [1 1", "syntax error, unexpected IDENT|6|9", UnusualField + "|0|9");
    }

    [TestMethod]
    public void Parse_ProgramEndingWhileRecovering_StopsWithoutAnotherError()
    {
        AssertErrors(". as {&", "syntax error, unexpected INVALID_CHARACTER|6|7");
        AssertErrors("(1 1", "syntax error, unexpected LITERAL, expecting '|' or ',' or ')'|3|4");
    }

    [TestMethod]
    public void Parse_BadEscape_IsReportedWhenItsTokenIsReached()
    {
        AssertErrors(
            "1 | (&) | 1 | \"\\q\" 2",
            "syntax error, unexpected INVALID_CHARACTER|5|6",
            "Invalid escape at line 1, column 4 (while parsing '\"\\q\"')|15|17",
            "syntax error, unexpected LITERAL, expecting end of file|19|20");
    }

    [TestMethod]
    public void Parse_ComparisonOfAComparison_IsAnError() =>
        AssertErrors("1 < 2 < 3", "syntax error, unexpected '<'|6|7");

    [TestMethod]
    public void Parse_StackLimitReachedByTheErrorSymbol_ReportsBoth() =>
        AssertErrors(new string('(', 9996), "syntax error, unexpected end of file|9995|9996", "memory exhausted|9995|9996");

    [TestMethod]
    [DataRow("(")]
    [DataRow("[")]
    [DataRow("{a:")]
    [DataRow("-")]
    [DataRow("if ")]
    [DataRow("\"\\(")]
    [DataRow("def f:")]
    public void Parse_HundredThousandLevelsOfNesting_StopsAtTheStackLimit(string opening)
    {
        JqParseResult result = JqParser.Parse(string.Concat(Enumerable.Repeat(opening, 100_000)));

        Assert.IsNull(result.Program);
        Assert.AreEqual("memory exhausted", result.Errors.Single().Message);
    }

    private static void AssertErrors(string program, params string[] expected)
    {
        JqParseResult result = JqParser.Parse(program);

        Assert.IsNull(result.Program);
        CollectionAssert.AreEqual(expected, result.Errors.Select(error => $"{error.Message}|{error.Start}|{error.End}").ToArray());
    }
}
