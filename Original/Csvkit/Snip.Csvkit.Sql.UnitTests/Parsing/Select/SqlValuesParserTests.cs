using Snip.Csvkit.Sql.Ast.Statements;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Expressions.ExpressionTrees;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Select.SelectTrees;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Select;

/// <summary>
/// <c>VALUES (expressions), ...</c>, from sqlite.org <c>lang_select.html</c> section 6 (SQLite 3.50.4). The row size
/// error's text and when it is raised were observed with the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlValuesParserTests
{
    [TestMethod]
    public void Parse_TwoRows_KeepsThemInOrder()
    {
        SqlSelectStatement tree = ParseSelect("VALUES (1, 2), (3, 4)");

        Assert.AreEqual(Statement(new SqlValuesBody([[Integer("1"), Integer("2")], [Integer("3"), Integer("4")]])), tree);
    }

    [TestMethod]
    [DataRow("VALUES (1),(1,2)", DisplayName = "Before the end (observed)")]
    [DataRow("VALUES (1,2),(1)", DisplayName = "A shorter row (observed)")]
    [DataRow("VALUES (1),(1,2),(1 WHERE", DisplayName = "Before a comma, ahead of a later syntax error (observed)")]
    [DataRow("VALUES (1),(1,2) UNION SELECT 1", DisplayName = "Before a compound operator (observed)")]
    [DataRow("VALUES (1),(1,2);", DisplayName = "Before a semicolon (observed)")]
    [DataRow("SELECT (VALUES (1),(1,2))", DisplayName = "Before a closing parenthesis (observed)")]
    public void Parse_RowOfAnotherSize_IsAllValuesMustHaveTheSameNumberOfTerms(string sql)
    {
        string error = SelectErrorOf(sql);

        Assert.AreEqual("all VALUES must have the same number of terms", error);
    }

    [TestMethod]
    [DataRow("VALUES (1),(1,2) WHERE", "near \"WHERE\": syntax error", DisplayName = "Before a keyword that cannot follow (observed)")]
    [DataRow("VALUES (1),(1,2) x", "near \"x\": syntax error", DisplayName = "Before a name (observed)")]
    [DataRow("VALUES (1),(1,2) LIMIT 1", "near \"LIMIT\": syntax error", DisplayName = "Before LIMIT (observed)")]
    [DataRow("VALUES (1),(1,2) + 1", "near \"+\": syntax error", DisplayName = "Before an operator (observed)")]
    [DataRow("VALUES", "incomplete input", DisplayName = "No rows (observed)")]
    [DataRow("VALUES ()", "near \")\": syntax error", DisplayName = "An empty row (observed)")]
    [DataRow("VALUES 1", "near \"1\": syntax error", DisplayName = "A row without parentheses (observed)")]
    [DataRow("VALUES (1", "incomplete input", DisplayName = "An unclosed row")]
    public void Parse_MalformedValues_IsSqlitesSyntaxError(string sql, string message)
    {
        string error = SelectErrorOf(sql);

        Assert.AreEqual(message, error);
    }
}
