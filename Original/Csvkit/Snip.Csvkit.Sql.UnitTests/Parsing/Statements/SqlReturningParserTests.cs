using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Expressions.ExpressionTrees;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Statements.StatementTrees;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Statements;

/// <summary>
/// The RETURNING clause (sqlite.org <c>lang_returning.html</c>, SQLite 3.50.4). Rows the page does not settle are
/// observed from the pinned sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlReturningParserTests
{
    [TestMethod]
    public void Parse_ColumnsAliasesAndStar_AreKept()
    {
        SqlDeleteStatement statement = (SqlDeleteStatement)ParseOne("DELETE FROM t RETURNING a AS z, x.b, *, a + 1 w, 'x' \"y\", a 'q'");

        SqlResultColumn[] columns =
        [
            new SqlExpressionResultColumn(Column("a"), "z", "a"),
            new SqlExpressionResultColumn(new SqlColumnExpression(null, "x", "b", false), null, "x.b"),
            new SqlStarResultColumn(null),
            new SqlExpressionResultColumn(Binary(SqlBinaryOperator.Add, Column("a"), Integer("1")), "w", "a + 1"),
            new SqlExpressionResultColumn(Text("x"), "y", "'x'"),
            new SqlExpressionResultColumn(Column("a"), "q", "a"),
        ];
        Assert.AreEqual(new SqlList<SqlResultColumn>(columns), statement.Returning);
    }

    /// <summary>Observed from the pinned sqlite3 3.50.4 shell.</summary>
    [TestMethod]
    [DataRow("insert into t values (1,2,3) returning t.*", "RETURNING may not use \"TABLE.*\" wildcards")]
    [DataRow("update t set a = 1 where 1 returning t.*", "RETURNING may not use \"TABLE.*\" wildcards")]
    [DataRow("insert into t values (1,2,3) returning;", "near \";\": syntax error")]
    [DataRow("insert into t values (1,2,3) returning a,;", "near \";\": syntax error")]
    [DataRow("insert into t values (1,2,3) returning a as;", "near \";\": syntax error")]
    [DataRow("insert into t values (1,2,3) returning a from;", "near \"from\": syntax error")]
    [DataRow("delete from t returning t.", "incomplete input")]
    public void Parse_Malformed_IsSqlitesError(string sql, string message)
    {
        string error = StatementErrorOf(sql);

        Assert.AreEqual(message, error);
    }
}
