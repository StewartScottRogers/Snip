using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.UnitTests.Parsing.Expressions;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Expressions.ExpressionTrees;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Statements.StatementTrees;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Statements;

/// <summary>
/// Column constraints (sqlite.org <c>syntax/column-constraint.html</c> and <c>lang_createtable.html</c>, SQLite 3.50.4).
/// Rows the pages do not settle are observed from the pinned sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlColumnConstraintParserTests
{
    [TestMethod]
    public void Parse_EveryConstraint_IsKeptInOrder()
    {
        SqlColumnDefinition definition = ParseColumn("a UNIQUE PRIMARY KEY NOT NULL DEFAULT 1 CHECK (1) REFERENCES u COLLATE nocase");

        SqlColumnConstraint[] constraints =
        [
            new SqlUniqueColumnConstraint(null, null),
            new SqlPrimaryKeyColumnConstraint(null, SqlSortDirection.Ascending, null, false),
            new SqlNotNullColumnConstraint(null, null),
            new SqlDefaultColumnConstraint(null, Integer("1")),
            new SqlCheckColumnConstraint(null, Integer("1"), "1"),
            new SqlReferencesColumnConstraint(null, new SqlForeignKeyReference("u", [])),
            new SqlCollateColumnConstraint(null, "nocase"),
        ];
        Assert.AreEqual(new SqlList<SqlColumnConstraint>(constraints), definition.Constraints);
    }

    [TestMethod]
    [DataRow("a INTEGER PRIMARY KEY", SqlSortDirection.Ascending, null, false)]
    [DataRow("a INTEGER PRIMARY KEY ASC AUTOINCREMENT", SqlSortDirection.Ascending, null, true)]
    [DataRow("a INTEGER PRIMARY KEY DESC ON CONFLICT REPLACE AUTOINCREMENT", SqlSortDirection.Descending, SqlConflictResolution.Replace, true)]
    public void Parse_PrimaryKey_KeepsDirectionConflictAndAutoincrement(string column, SqlSortDirection direction, SqlConflictResolution? onConflict, bool isAutoincrement)
    {
        SqlColumnDefinition definition = ParseColumn(column);

        Assert.AreEqual(new SqlPrimaryKeyColumnConstraint(null, direction, onConflict, isAutoincrement), definition.Constraints.Single());
    }

    [TestMethod]
    [DataRow("ROLLBACK", SqlConflictResolution.Rollback)]
    [DataRow("abort", SqlConflictResolution.Abort)]
    [DataRow("FAIL", SqlConflictResolution.Fail)]
    [DataRow("IGNORE", SqlConflictResolution.Ignore)]
    [DataRow("REPLACE", SqlConflictResolution.Replace)]
    public void Parse_NotNullAndUniqueOnConflict_KeepTheAlgorithm(string algorithm, SqlConflictResolution resolution)
    {
        SqlColumnDefinition definition = ParseColumn($"a NOT NULL ON CONFLICT {algorithm} UNIQUE ON CONFLICT {algorithm}");

        SqlColumnConstraint[] constraints = [new SqlNotNullColumnConstraint(null, resolution), new SqlUniqueColumnConstraint(null, resolution)];
        Assert.AreEqual(new SqlList<SqlColumnConstraint>(constraints), definition.Constraints);
    }

    /// <summary>Observed: <c>NULL [ON CONFLICT ...]</c> and a standalone <c>[NOT] DEFERRABLE ...</c> parse and change nothing.</summary>
    [TestMethod]
    [DataRow("a NULL")]
    [DataRow("a NULL ON CONFLICT IGNORE")]
    [DataRow("a CONSTRAINT c NULL")]
    [DataRow("a DEFERRABLE")]
    [DataRow("a NOT DEFERRABLE INITIALLY IMMEDIATE")]
    [DataRow("a DEFERRABLE INITIALLY DEFERRED DEFERRABLE")]
    public void Parse_NullOrDeferrable_LeavesNoConstraint(string column)
    {
        SqlColumnDefinition definition = ParseColumn(column);

        Assert.IsEmpty(definition.Constraints);
    }

    [TestMethod]
    public void Parse_CheckAndCollate_KeepTheirParts()
    {
        SqlColumnDefinition definition = ParseColumn("a CHECK (a > 0) COLLATE 'nocase' COLLATE binary");

        SqlColumnConstraint[] constraints =
        [
            new SqlCheckColumnConstraint(null, Binary(SqlBinaryOperator.Greater, Column("a"), Integer("0")), "a > 0"),
            new SqlCollateColumnConstraint(null, "nocase"),
            new SqlCollateColumnConstraint(null, "binary"),
        ];
        Assert.AreEqual(new SqlList<SqlColumnConstraint>(constraints), definition.Constraints);
    }

    /// <summary>Observed: a column's unnamed CHECK fails as <c>CHECK constraint failed: a&gt;0</c>, as written.</summary>
    [TestMethod]
    public void Parse_Check_KeepsTheConditionAsWritten()
    {
        SqlColumnDefinition definition = ParseColumn("a CHECK(a>0)");

        Assert.AreEqual("a>0", ((SqlCheckColumnConstraint)definition.Constraints.Single()).Text);
    }

    /// <summary>Observed: <c>CHECK ((SELECT 1))</c> parses (SQLite then refuses the subquery when it builds the table).</summary>
    [TestMethod]
    public void Parse_CheckOfParenthesizedSubquery_IsTheSubquery()
    {
        SqlColumnDefinition definition = ParseColumn("a CHECK ((SELECT 1))");

        Assert.AreEqual(new SqlCheckColumnConstraint(null, new SqlSubqueryExpression(ExpressionTrees.Select(Integer("1"), "1")), "(SELECT 1)"), definition.Constraints.Single());
    }

    [TestMethod]
    [DataRow("x AS (1)", false)]
    [DataRow("x AS (1) VIRTUAL", false)]
    [DataRow("x AS (1) STORED", true)]
    [DataRow("x AS (1) stored", true)]
    [DataRow("x GENERATED ALWAYS AS (1) virtual", false)]
    [DataRow("x NOT NULL GENERATED ALWAYS AS (1) Stored", true)]
    public void Parse_Generated_KeepsExpressionAndStorage(string column, bool isStored)
    {
        SqlColumnDefinition definition = ParseColumn(column);

        Assert.AreEqual(new SqlGeneratedColumnConstraint(null, Integer("1"), isStored), definition.Constraints[^1]);
    }

    /// <summary>Observed from the pinned sqlite3 3.50.4 shell.</summary>
    [TestMethod]
    [DataRow("CREATE TABLE t(x, a as (1) foo)", "error in generated column \"a\"")]
    [DataRow("CREATE TABLE t(x, a as (1) \"stored\")", "error in generated column \"a\"")]
    [DataRow("CREATE TABLE t(x, a as (1) key)", "error in generated column \"a\"")]
    [DataRow("CREATE TABLE t(x, a as (1) 'stored')", "near \"'stored'\": syntax error")]
    [DataRow("CREATE TABLE t(x, a as (1) stored stored)", "near \"stored\": syntax error")]
    [DataRow("CREATE TABLE t(x, a as 1)", "near \"1\": syntax error")]
    [DataRow("CREATE TABLE t(x, a as (select 1))", "near \"select\": syntax error")]
    [DataRow("CREATE TABLE t(x, a int generated always as)", "near \")\": syntax error")]
    [DataRow("CREATE TABLE t(x, a not null generated as (1))", "near \"as\": syntax error")]
    [DataRow("CREATE TABLE t(a not)", "near \")\": syntax error")]
    [DataRow("CREATE TABLE t(a not null on conflict)", "near \")\": syntax error")]
    [DataRow("CREATE TABLE t(a not null on conflict foo)", "near \"foo\": syntax error")]
    [DataRow("CREATE TABLE t(a not null on)", "near \")\": syntax error")]
    [DataRow("CREATE TABLE z(a primary key on conflict)", "near \")\": syntax error")]
    [DataRow("CREATE TABLE z(a primary key autoincrement desc)", "near \"desc\": syntax error")]
    [DataRow("CREATE TABLE z(a integer primary key autoincrement on conflict fail)", "near \"on\": syntax error")]
    [DataRow("CREATE TABLE t(a check)", "near \")\": syntax error")]
    [DataRow("CREATE TABLE t(a check(a)", "incomplete input")]
    [DataRow("CREATE TABLE z(a check(a) on conflict ignore)", "near \"on\": syntax error")]
    [DataRow("CREATE TABLE t(a collate)", "near \")\": syntax error")]
    [DataRow("CREATE TABLE t(x, a deferrable initially)", "near \")\": syntax error")]
    public void Parse_Malformed_IsSqlitesError(string sql, string message)
    {
        string error = StatementErrorOf(sql);

        Assert.AreEqual(message, error);
    }
}
