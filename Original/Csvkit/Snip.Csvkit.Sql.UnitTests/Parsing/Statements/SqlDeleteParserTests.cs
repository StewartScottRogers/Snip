using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Expressions.ExpressionTrees;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Statements.StatementTrees;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Statements;

/// <summary>
/// DELETE (sqlite.org <c>lang_delete.html</c>, SQLite 3.50.4). Error rows are observed from the pinned sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlDeleteParserTests
{
    [TestMethod]
    public void Parse_Plain_KeepsTheTable()
    {
        SqlStatement statement = ParseOne("DELETE FROM t");

        Assert.AreEqual(new SqlDeleteStatement([], TableT, null, null, []), statement);
    }

    [TestMethod]
    public void Parse_EveryPart_IsKept()
    {
        SqlStatement statement = ParseOne("DELETE FROM main.t AS x NOT INDEXED WHERE x.a = 1 RETURNING a");

        SqlBinaryExpression where = Binary(SqlBinaryOperator.Equal, new SqlColumnExpression(null, "x", "a", false), Integer("1"));
        SqlDeleteStatement expected = new([], new SqlQualifiedName("main", "t"), "x", where, [new SqlExpressionResultColumn(Column("a"), null, "a")]);
        Assert.AreEqual(expected, statement);
    }

    /// <summary>Observed from the pinned sqlite3 3.50.4 shell.</summary>
    [TestMethod]
    [DataRow("delete t", "near \"t\": syntax error")]
    [DataRow("delete from t where;", "near \";\": syntax error")]
    [DataRow("delete from t order by a limit 1", "near \"order\": syntax error")]
    [DataRow("delete from t x", "near \"x\": syntax error")]
    public void Parse_Malformed_IsSqlitesSyntaxError(string sql, string message)
    {
        string error = StatementErrorOf(sql);

        Assert.AreEqual(message, error);
    }
}
