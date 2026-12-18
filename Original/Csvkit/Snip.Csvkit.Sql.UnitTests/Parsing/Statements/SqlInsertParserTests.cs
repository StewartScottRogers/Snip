using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.UnitTests.Parsing.Expressions;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Expressions.ExpressionTrees;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Statements.StatementTrees;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Statements;

/// <summary>
/// INSERT and REPLACE (sqlite.org <c>lang_insert.html</c>, SQLite 3.50.4): the OR algorithms csvsql's
/// <c>--prefix</c> writes, VALUES, SELECT and DEFAULT VALUES. Error rows are observed from the pinned sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlInsertParserTests
{
    private static readonly SqlSelectStatement ValuesOneTwo = ExpressionTrees.Select(new SqlRowValueExpression([Integer("1"), Integer("2")]), "(1, 2)");

    [TestMethod]
    public void Parse_Values_IsGivenToTheSelectParser()
    {
        SqlStatement statement = ParseOne("INSERT INTO t VALUES (1, 2)");

        Assert.AreEqual(new SqlInsertStatement([], null, TableT, null, [], ValuesOneTwo, [], []), statement);
    }

    [TestMethod]
    public void Parse_ColumnsAliasAndSchema_AreKept()
    {
        SqlStatement statement = ParseOne("INSERT INTO main.t AS x ('a', \"b\") SELECT 1");

        Assert.AreEqual(new SqlInsertStatement([], null, new SqlQualifiedName("main", "t"), "x", ["a", "b"], ExpressionTrees.Select(Integer("1"), "1"), [], []), statement);
    }

    [TestMethod]
    [DataRow("INSERT OR ROLLBACK INTO t VALUES (1, 2)", SqlConflictResolution.Rollback)]
    [DataRow("INSERT OR ABORT INTO t VALUES (1, 2)", SqlConflictResolution.Abort)]
    [DataRow("INSERT OR FAIL INTO t VALUES (1, 2)", SqlConflictResolution.Fail)]
    [DataRow("insert or ignore into t values (1, 2)", SqlConflictResolution.Ignore)]
    [DataRow("INSERT OR REPLACE INTO t VALUES (1, 2)", SqlConflictResolution.Replace)]
    [DataRow("REPLACE INTO t VALUES (1, 2)", SqlConflictResolution.Replace)]
    public void Parse_OrAlgorithm_IsKept(string sql, SqlConflictResolution resolution)
    {
        SqlStatement statement = ParseOne(sql);

        Assert.AreEqual(new SqlInsertStatement([], resolution, TableT, null, [], ValuesOneTwo, [], []), statement);
    }

    [TestMethod]
    public void Parse_DefaultValues_HasNoSource()
    {
        SqlStatement statement = ParseOne("INSERT INTO t DEFAULT VALUES RETURNING *");

        Assert.AreEqual(new SqlInsertStatement([], null, TableT, null, [], null, [], [new SqlStarResultColumn(null)]), statement);
    }

    [TestMethod]
    public void Parse_UpsertAndReturning_AreKept()
    {
        SqlStatement statement = ParseOne("INSERT INTO t VALUES (1, 2) ON CONFLICT DO NOTHING RETURNING a");

        SqlUpsertClause upsert = new([], null, null, null);
        Assert.AreEqual(new SqlInsertStatement([], null, TableT, null, [], ValuesOneTwo, [upsert], [new SqlExpressionResultColumn(Column("a"), null, "a")]), statement);
    }

    /// <summary>Observed from the pinned sqlite3 3.50.4 shell.</summary>
    [TestMethod]
    [DataRow("insert into t default values on conflict do nothing", "near \"on\": syntax error")]
    [DataRow("insert into t default;", "near \";\": syntax error")]
    [DataRow("insert or foo into t values (1,2,3)", "near \"foo\": syntax error")]
    [DataRow("insert or into t values (1,2,3)", "near \"into\": syntax error")]
    [DataRow("replace or ignore into t values (1,2,3)", "near \"or\": syntax error")]
    [DataRow("insert t values (1,2,3)", "near \"t\": syntax error")]
    [DataRow("insert into t;", "near \";\": syntax error")]
    [DataRow("insert into t()", "near \")\": syntax error")]
    [DataRow("insert into t (a,) values (1)", "near \")\": syntax error")]
    [DataRow("insert into t x values (1,2,3)", "near \"x\": syntax error")]
    [DataRow("insert into t values (1,2,3) x", "near \"x\": syntax error")]
    public void Parse_Malformed_IsSqlitesSyntaxError(string sql, string message)
    {
        string error = StatementErrorOf(sql);

        Assert.AreEqual(message, error);
    }
}
