using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Statements;
using static Snip.Csvkit.Sql.UnitTests.Execution.Statements.StatementScripts;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>
/// When an upsert's target is an index's expression: sqlite.org <c>lang_upsert.html</c>, SQLite 3.50.4 documentation, with
/// the answers observed from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlSameExpressionTests
{
    [TestMethod]
    [DataRow("a", "t.\"A\"", true)]
    [DataRow("a", "b", false)]
    [DataRow("a", "1", false)]
    [DataRow("a + b", "a", false)]
    [DataRow("-b", "b", false)]
    [DataRow("abs(a)", "a", false)]
    [DataRow("CAST(a AS text)", "a", false)]
    [DataRow("(a COLLATE NOCASE) || 'x'", "a || 'x'", false)]
    [DataRow("a + b", "A+b", true)]
    [DataRow("a + b", "b + a", false)]
    [DataRow("a + b", "a + a", false)]
    [DataRow("a + b", "a - b", false)]
    [DataRow("-b", "-\"b\"", true)]
    [DataRow("-b", "+b", false)]
    [DataRow("-b", "-a", false)]
    [DataRow("abs(a)", "ABS(\"a\")", true)]
    [DataRow("abs(a)", "lower(a)", false)]
    [DataRow("abs(a)", "abs(b)", false)]
    [DataRow("round(a)", "round(a, 1)", false)]
    [DataRow("CAST(a AS text)", "cast(A as text)", true)]
    [DataRow("CAST(a AS text)", "CAST(a AS TEXT)", false, DisplayName = "Observed: a CAST's type name must be written alike")]
    [DataRow("CAST(a AS text)", "CAST(b AS text)", false)]
    [DataRow("(a COLLATE NOCASE) || 'x'", "(a collate nocase) || 'x'", true)]
    [DataRow("(a COLLATE NOCASE) || 'x'", "(a COLLATE RTRIM) || 'x'", false)]
    [DataRow("(a COLLATE NOCASE) || 'x'", "(b COLLATE NOCASE) || 'x'", false)]
    [DataRow("a || 'x'", "a || 'y'", false)]
    [DataRow("b IN (1, 2)", "b in (1,2)", true)]
    [DataRow("b IN (1, 2)", "b", false)]
    public void In_TwoExpressions_ComparesTheirTrees(string left, string right, bool expected)
    {
        SqlStatementExecutor database = NewDatabase();
        Run(database, "CREATE TABLE t(a, b)");
        SqlTable table = database.Catalogue.FindTable(new SqlQualifiedName(null, "t"))!;

        bool isSame = SqlSameExpression.In(table, ExpressionOf(left), ExpressionOf(right));

        Assert.AreEqual(expected, isSame);
    }

    private static SqlExpression ExpressionOf(string sql)
    {
        SqlSelectStatement select = (SqlSelectStatement)Parse("SELECT " + sql)[0];
        return ((SqlExpressionResultColumn)((SqlSelectCore)select.Body).Columns[0]).Expression;
    }
}
