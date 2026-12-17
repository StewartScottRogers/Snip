using System.Text.RegularExpressions;

namespace Snip.Jq.Parser.UnitTests;

/// <summary>
/// Each program's errors as the pinned jq-1.8.2 binary writes them (measured with <c>jq -n</c>), without the closing
/// <c>jq: N compile errors</c> line. The line ending is the caller's, so the expectations hold on every platform.
/// </summary>
[TestClass]
public sealed class JqParserErrorTests
{
    [TestMethod]
    public void RendersTheDotPlusSyntaxErrorAsJqDoes()
    {
        JqParseResult result = JqParser.Parse(".+");

        Assert.IsNull(result.Program);
        Assert.AreEqual(
            "jq: error: syntax error, unexpected end of file at <top-level>, line 1, column 2:\r\n    .+\r\n     ^\r\n",
            result.RenderErrors("\r\n"));
    }

    [TestMethod]
    [DataRow("break", "syntax error, unexpected end of file, expecting BINDING|1|1|    break|    ^^^^^", "break requires a label to break to|1|1|    break|    ^^^^^")]
    [DataRow(". foo", "syntax error, unexpected end of file|1|3|    . foo|      ^^^", "try .[\"field\"] instead of .field for unusually named fields|1|1|    . foo|    ^^^^^")]
    [DataRow(". 1", "syntax error, unexpected LITERAL|1|3|    . 1|      ^", "try .[\"field\"] instead of .field for unusually named fields|1|1|    . 1|    ^^^")]
    [DataRow(".a | (1", "syntax error, unexpected end of file, expecting '|' or ',' or ')'|1|7|    .a | (1|          ^")]
    [DataRow("if 1 then 2 ]", "syntax error, unexpected INVALID_CHARACTER|1|13|    if 1 then 2 ]|                ^", "Possibly unterminated 'if' statement|1|1|    if 1 then 2 ]|    ^^^^^^^^^^^^^")]
    [DataRow("if 1 then\n2 ]", "syntax error, unexpected INVALID_CHARACTER|2|3|    2 ]|      ^", "Possibly unterminated 'if' statement|1|1|    if 1 then|    ^^^^^^^^^")]
    [DataRow("try 1 catch ]", "syntax error, unexpected INVALID_CHARACTER|1|13|    try 1 catch ]|                ^", "Possibly unterminated 'try' statement|1|1|    try 1 catch ]|    ^^^^^^^^^^^^^")]
    [DataRow("(]", "syntax error, unexpected INVALID_CHARACTER|1|2|    (]|     ^")]
    [DataRow("[]]", "syntax error, unexpected INVALID_CHARACTER, expecting end of file|1|3|    []]|      ^")]
    [DataRow(".[]]", "syntax error, unexpected INVALID_CHARACTER, expecting end of file|1|4|    .[]]|       ^")]
    [DataRow("{]}", "syntax error, unexpected INVALID_CHARACTER|1|2|    {]}|     ^")]
    [DataRow(". as {]: $a} | 1", "syntax error, unexpected INVALID_CHARACTER|1|7|    . as {]: $a} | 1|          ^", "May need parentheses around object key expression|1|7|    . as {]: $a} | 1|          ^^^^^")]
    [DataRow("{]:1}", "syntax error, unexpected INVALID_CHARACTER|1|2|    {]:1}|     ^", "May need parentheses around object key expression|1|2|    {]:1}|     ^")]
    [DataRow("\"abc", "syntax error, unexpected end of file, expecting QQSTRING_TEXT or QQSTRING_INTERP_START or QQSTRING_END|1|2|    \"abc|     ^^^")]
    [DataRow(".a[]]", "syntax error, unexpected INVALID_CHARACTER, expecting end of file|1|5|    .a[]]|        ^")]
    [DataRow("{(1):2}", "Cannot use number (1) as object key|1|3|    {(1):2}|      ^")]
    [DataRow("{(true):2}", "Cannot use boolean (true) as object key|1|3|    {(true):2}|      ^^^^")]
    [DataRow("{(null):2}", "Cannot use null (null) as object key|1|3|    {(null):2}|      ^^^^")]
    [DataRow(". as {(1): $a} | 1", "Cannot use number (1) as object key|1|8|    . as {(1): $a} | 1|           ^")]
    [DataRow("module 1; .", "Module metadata must be an object|1|8|    module 1; .|           ^")]
    [DataRow("module {\"a\"}; .", "Module metadata must be constant|1|8|    module {\"a\"}; .|           ^^^^^")]
    [DataRow("module {(.a): 1}; .", "Module metadata must be constant|1|8|    module {(.a): 1}; .|           ^^^^^^^^^")]
    [DataRow("module \"s\"; .", "Module metadata must be an object|1|8|    module \"s\"; .|           ^^^")]
    [DataRow("module [1]; .", "Module metadata must be an object|1|8|    module [1]; .|           ^^^")]
    [DataRow("module {\"\\(1)\": 1}; .", "Module metadata must be constant|1|8|    module {\"\\(1)\": 1}; .|           ^^^^^^^^^^^")]
    [DataRow("module [.]; .", "Module metadata must be constant|1|8|    module [.]; .|           ^^^")]
    [DataRow("module [., 1]; .", "Module metadata must be constant|1|8|    module [., 1]; .|           ^^^^^^")]
    [DataRow("module [1, .]; .", "Module metadata must be constant|1|8|    module [1, .]; .|           ^^^^^^")]
    [DataRow("1 == 2 == 3", "syntax error, unexpected ==|1|8|    1 == 2 == 3|           ^^")]
    [DataRow(".a = 1 = 2", "syntax error, unexpected '='|1|8|    .a = 1 = 2|           ^")]
    [DataRow("module {a:.}; .", "Module metadata must be constant|1|8|    module {a:.}; .|           ^^^^^")]
    [DataRow("import \"\\(1)\" as x; .", "Import path must be constant|1|8|    import \"\\(1)\" as x; .|           ^^^^^^")]
    [DataRow("include \"a\" 1; .", "Module metadata must be an object|1|13|    include \"a\" 1; .|                ^")]
    [DataRow("\"\\q\"", "Invalid escape at line 1, column 4 (while parsing '\"\\q\"')|1|2|    \"\\q\"|     ^^")]
    [DataRow("1 +\n  . | ]", "syntax error, unexpected INVALID_CHARACTER|2|7|      . | ]|          ^")]
    [DataRow(". as [$a] | $a]", "syntax error, unexpected INVALID_CHARACTER, expecting end of file|1|15|    . as [$a] | $a]|                  ^")]
    [DataRow("1 2", "syntax error, unexpected LITERAL, expecting end of file|1|3|    1 2|      ^")]
    [DataRow(")", "syntax error, unexpected INVALID_CHARACTER, expecting end of file|1|1|    )|    ^")]
    [DataRow("..a", "syntax error, unexpected IDENT, expecting end of file|1|3|    ..a|      ^")]
    [DataRow(".a.b.[", "syntax error, unexpected end of file|1|6|    .a.b.[|         ^")]
    [DataRow("def f: ; 1", "syntax error, unexpected ';'|1|8|    def f: ; 1|           ^")]
    [DataRow("(1 1)", "syntax error, unexpected LITERAL, expecting '|' or ',' or ')'|1|4|    (1 1)|       ^")]
    [DataRow("[1 1]", "syntax error, unexpected LITERAL, expecting '|' or ',' or ']'|1|4|    [1 1]|       ^")]
    [DataRow(".[1 1]", "syntax error, unexpected LITERAL, expecting '|' or ',' or ':' or ']'|1|5|    .[1 1]|        ^")]
    [DataRow("{a 1}", "syntax error, unexpected LITERAL, expecting '}'|1|4|    {a 1}|       ^")]
    [DataRow("(1", "syntax error, unexpected end of file, expecting '|' or ',' or ')'|1|2|    (1|     ^")]
    [DataRow("reduce . as [$a (0; 1)", "syntax error, unexpected '(', expecting ',' or ']'|1|17|    reduce . as [$a (0; 1)|                    ^")]
    [DataRow(".a.b.c.d e f g", "syntax error, unexpected IDENT, expecting end of file|1|10|    .a.b.c.d e f g|             ^")]
    [DataRow("{\"a\" 1}", "syntax error, unexpected LITERAL, expecting '}'|1|6|    {\"a\" 1}|         ^")]
    public void ReportsTheErrorsJqReports(string program, string first, string? second = null)
    {
        JqParseResult result = JqParser.Parse(program);

        Assert.IsNull(result.Program);
        Assert.AreEqual(Expected(first) + (second is null ? string.Empty : Expected(second)), result.RenderErrors("\n"));
    }

    [TestMethod]
    public void ReportsMemoryExhaustedWhereJqsStackLimitIsReached()
    {
        JqParseResult result = JqParser.Parse(new string('(', 10000));

        Assert.AreEqual(1, result.Errors.Count);
        Assert.AreEqual(new JqSyntaxError("memory exhausted", 9996, 9997), result.Errors[0]);
    }

    private static string Expected(string error)
    {
        Match parts = Regex.Match(error, @"^(.*?)\|(\d+)\|(\d+)\|(    .*)\|( *\^*)$");
        string message = parts.Groups[1].Value;
        return $"jq: error: {message} at <top-level>, line {parts.Groups[2].Value}, column {parts.Groups[3].Value}:\n{parts.Groups[4].Value}\n{parts.Groups[5].Value}\n";
    }
}
