using Snip.Csvkit.Sql.Lexing;

namespace Snip.Csvkit.Sql.UnitTests.Lexing;

/// <summary>
/// Parameters (sqlite.org <c>lang_expr.html</c> section 4, "Parameters"), SQLite 3.50.4. Rows marked "observed" were run
/// through the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlParameterScannerTests
{
    [TestMethod]
    [DataRow("?", DisplayName = "A question mark not followed by a number")]
    [DataRow("?1", DisplayName = "?NNN")]
    [DataRow("?0001", DisplayName = "?NNN with leading zeroes")]
    [DataRow("?0", DisplayName = "?0 is a token; its range is the parser's question (observed: variable number must be between ?1 and ?32766)")]
    [DataRow(":a", DisplayName = ":AAAA")]
    [DataRow(":1", DisplayName = "Digits are name characters")]
    [DataRow("@a", DisplayName = "@AAAA works exactly like a colon")]
    [DataRow("@1a", DisplayName = "@ with digits and letters")]
    [DataRow("#a", DisplayName = "#AAAA (observed: accepted as a parameter)")]
    [DataRow("$a", DisplayName = "$AAAA")]
    [DataRow("$a::b", DisplayName = "The name can include \"::\"")]
    [DataRow("$a::b::c", DisplayName = "One or more occurrences of \"::\"")]
    [DataRow("$::a", DisplayName = "\"::\" before the name (observed)")]
    [DataRow("@a::", DisplayName = "A trailing \"::\" (observed)")]
    [DataRow("$a(b)", DisplayName = "A suffix in \"(...)\"")]
    [DataRow("$a(b::c)", DisplayName = "The suffix holds any text without whitespace")]
    [DataRow(":a(b)", DisplayName = "A colon takes the suffix too (observed)")]
    public void Tokenize_AParameter_IsAParameterValuedAsWritten(string sql)
    {
        SqlToken token = LexedTokens.Single(sql);

        Assert.AreEqual(new SqlToken(SqlTokenKind.Parameter, sql, sql, 0), token);
    }

    [TestMethod]
    [DataRow("?12a", "Parameter:?12 Identifier:a", DisplayName = "?NNN takes only digits")]
    [DataRow("?1_0", "Parameter:?1 Identifier:_0", DisplayName = "?NNN takes no separator")]
    [DataRow("$a(b)c", "Parameter:$a(b) Identifier:c", DisplayName = "The suffix ends the parameter")]
    [DataRow("$a:b", "Parameter:$a Parameter::b", DisplayName = "A single colon starts another parameter (observed: near \":b\")")]
    public void Tokenize_AParameterBesideOtherTokens_SplitsThem(string sql, string expected)
    {
        string description = LexedTokens.Describe(sql);

        Assert.AreEqual(expected, description);
    }
}
