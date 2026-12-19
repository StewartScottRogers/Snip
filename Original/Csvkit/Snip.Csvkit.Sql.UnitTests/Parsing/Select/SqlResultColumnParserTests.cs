using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Expressions.ExpressionTrees;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Select.SelectTrees;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Select;

/// <summary>
/// Result columns, from sqlite.org <c>syntax/result-column.html</c> (<c>expr [[AS] alias]</c>, <c>*</c>,
/// <c>table-name.*</c>), SQLite 3.50.4. Rows marked observed were measured with the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlResultColumnParserTests
{
    [TestMethod]
    public void ParseList_StarsAndExpressions_KeepsThemInOrder()
    {
        SqlList<SqlResultColumn> columns = ColumnsOf("SELECT *, t.*, \"u\".*, a + 1 AS b, a+1 FROM t");

        SqlResultColumn[] expected =
        [
            Star(),
            new SqlStarResultColumn("t"),
            new SqlStarResultColumn("u"),
            Column(Binary(SqlBinaryOperator.Add, Column("a"), Integer("1")), "a + 1", "b"),
            Column(Binary(SqlBinaryOperator.Add, Column("a"), Integer("1")), "a+1"),
        ];
        Assert.AreEqual(new SqlList<SqlResultColumn>(expected), columns);
    }

    [TestMethod]
    public void ParseList_ExpressionText_RunsFromItsFirstTokenToItsLast()
    {
        SqlList<SqlResultColumn> columns = ColumnsOf("SELECT  a /* x */ +  1  -- y\n , 2");

        Assert.AreEqual("a /* x */ +  1", ((SqlExpressionResultColumn)columns[0]).Text);
    }

    [TestMethod]
    public void ParseList_KeywordTableStar_KeepsItsCase()
    {
        SqlList<SqlResultColumn> columns = ColumnsOf("SELECT key.* FROM t AS key");

        Assert.AreEqual(new SqlStarResultColumn("key"), columns[0]);
    }

    [TestMethod]
    [DataRow("SELECT main.t.* FROM t", "near \"*\": syntax error", DisplayName = "Schema-qualified star (observed)")]
    [DataRow("SELECT t. FROM t", "near \"FROM\": syntax error", DisplayName = "Dot without a star (observed)")]
    [DataRow("SELECT *.a", "near \".\": syntax error", DisplayName = "Star then a dot (observed)")]
    public void ParseList_MalformedColumn_IsSqlitesSyntaxError(string sql, string message)
    {
        string error = SelectErrorOf(sql);

        Assert.AreEqual(message, error);
    }
}
