using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Expressions.ExpressionTrees;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Statements.StatementTrees;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Statements;

/// <summary>
/// The upsert clauses of INSERT (sqlite.org <c>lang_upsert.html</c>, SQLite 3.50.4). Error rows are observed from the
/// pinned sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlUpsertParserTests
{
    private static SqlList<SqlUpsertClause> UpsertsOf(string sql) => ((SqlInsertStatement)ParseOne(sql)).Upserts;

    [TestMethod]
    public void Parse_TargetedThenUntargeted_KeepsBothInOrder()
    {
        SqlList<SqlUpsertClause> upserts = UpsertsOf(
            "INSERT INTO t VALUES (1) ON CONFLICT (a COLLATE nocase DESC) WHERE a > 0 DO UPDATE SET b = 1, (c, a) = (2, 3) WHERE b > 0 ON CONFLICT DO NOTHING");

        SqlUpsertClause first = new(
            [new(new SqlCollateExpression(Column("a"), "nocase"), SqlSortDirection.Descending)],
            Binary(SqlBinaryOperator.Greater, Column("a"), Integer("0")),
            [new(["b"], Integer("1")), new(["c", "a"], new SqlRowValueExpression([Integer("2"), Integer("3")]))],
            Binary(SqlBinaryOperator.Greater, Column("b"), Integer("0")));
        SqlUpsertClause second = new([], null, null, null);
        Assert.AreEqual(new SqlList<SqlUpsertClause>([first, second]), upserts);
    }

    [TestMethod]
    public void Parse_TargetedDoNothingThenDoUpdate_KeepsEach()
    {
        SqlList<SqlUpsertClause> upserts = UpsertsOf("INSERT INTO t VALUES (1) ON CONFLICT (a) DO NOTHING ON CONFLICT DO UPDATE SET a = 1");

        SqlUpsertClause first = new([new(Column("a"), SqlSortDirection.Ascending)], null, null, null);
        SqlUpsertClause second = new([], null, [new(["a"], Integer("1"))], null);
        Assert.AreEqual(new SqlList<SqlUpsertClause>([first, second]), upserts);
    }

    /// <summary>Observed from the pinned sqlite3 3.50.4 shell.</summary>
    [TestMethod]
    [DataRow("insert into t values (1,2,3) on conflict do nothing on conflict do nothing", "near \"on\": syntax error")]
    [DataRow("insert into t values (1,2,3) on conflict do;", "near \";\": syntax error")]
    [DataRow("insert into t values (1,2,3) on conflict do update;", "near \";\": syntax error")]
    [DataRow("insert into t values (1,2,3) on conflict do update set;", "near \";\": syntax error")]
    [DataRow("insert into t values (1,2,3) on conflict (a) where;", "near \";\": syntax error")]
    [DataRow("insert into t values (1,2,3) on conflict ();", "near \")\": syntax error")]
    [DataRow("insert into t values (1,2,3) on;", "near \";\": syntax error")]
    [DataRow("insert into t values (1,2,3) on conflict (a nulls first) do nothing", "unsupported use of NULLS FIRST")]
    public void Parse_Malformed_IsSqlitesError(string sql, string message)
    {
        string error = StatementErrorOf(sql);

        Assert.AreEqual(message, error);
    }
}
