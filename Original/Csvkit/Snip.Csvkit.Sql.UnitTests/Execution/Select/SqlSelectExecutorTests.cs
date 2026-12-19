using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Storage;
using static Snip.Csvkit.Sql.UnitTests.Execution.Select.SelectQueries;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Select;

/// <summary>
/// Whole SELECT statements: sqlite.org <c>lang_select.html</c> sections 2 (WHERE, result columns, no FROM) and 6
/// (VALUES), <c>lang_expr.html</c> sections 4 (parameters) and 11 to 13 (subqueries, EXISTS, IN), SQLite 3.50.4
/// documentation. Expected rows are the sqlite3 3.50.4 shell's for the tables of <see cref="SelectQueries"/>.
/// </summary>
[TestClass]
public sealed class SqlSelectExecutorTests
{
    [TestMethod]
    [DataRow("SELECT a FROM t WHERE b > 'x'", "'a'\n2\nNULL", DisplayName = "2: WHERE keeps the rows it is true for")]
    [DataRow("SELECT b FROM t WHERE a", "'b'\n'x'\n'y'", DisplayName = "2: a NULL condition drops the row")]
    [DataRow("SELECT b FROM t WHERE a = 1 OR a IS NULL", "'b'\n'x'\n'z'")]
    [DataRow("SELECT * FROM (SELECT i FROM n) WHERE i = '2'", "'i'\n2", DisplayName = "A subquery column keeps its affinity (observed)")]
    [DataRow("SELECT * FROM (SELECT i+0 AS i FROM n) WHERE i = '2'", "'i'", DisplayName = "An expression has none (observed)")]
    [DataRow("SELECT * FROM (SELECT CAST(i AS TEXT) AS i FROM n) WHERE i = 2", "'i'\n'2'", DisplayName = "A CAST's (observed)")]
    [DataRow("SELECT * FROM (SELECT s FROM n) WHERE s = 'B'", "'s'\n'b'\n'B'", DisplayName = "A subquery column keeps its collation (observed)")]
    [DataRow("SELECT * FROM (SELECT s || '' AS s FROM n) WHERE s = 'B'", "'s'\n'B'")]
    [DataRow("SELECT * FROM (SELECT i COLLATE nocase AS j, s COLLATE binary AS k FROM n) WHERE k = 'B'", "'j','k'\nNULL,'B'", DisplayName = "And its COLLATE (observed)")]
    public void Execute_Where_KeepsRowsWhereTrue(string sql, string expected)
    {
        string result = Show(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("SELECT 1+1, 'x'", "'1+1','''x'''\n2,'x'", DisplayName = "2: no FROM is one row")]
    [DataRow("SELECT 1 WHERE 0", "'1'")]
    [DataRow("VALUES (1,2)", "'column1','column2'\n1,2", DisplayName = "6: VALUES")]
    [DataRow("VALUES (1, 'a'), (NULL, 2.5)", "'column1','column2'\n1,'a'\nNULL,2.5")]
    [DataRow("SELECT CURRENT_DATE", "'CURRENT_DATE'\n'2026-12-18'", DisplayName = "The statement's time")]
    [DataRow("SELECT a FROM t WHERE b = :p OR ?1 IS NULL", "'a'\n1\n2\nNULL", DisplayName = "lang_expr 4: an unbound parameter is NULL")]
    public void Execute_Statement_ReturnsItsRows(string sql, string expected)
    {
        string result = Show(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    public void Execute_BoundParameter_ReadsItsValue()
    {
        SqlSelectEnvironment environment = Environment() with { Parameters = new Dictionary<string, SqlValue> { [":p"] = S("y") } };

        string result = Show("SELECT a FROM t WHERE b = :p", environment);

        Assert.AreEqual("'a'\n2", result);
    }

    [TestMethod]
    [DataRow("SELECT a, (SELECT c FROM u WHERE u.b = t.b) FROM t", "'a','(SELECT c FROM u WHERE u.b = t.b)'\n1,1.5\n2,2.5\nNULL,NULL", DisplayName = "11: a correlated scalar subquery")]
    [DataRow("SELECT a, (SELECT c FROM u WHERE b = t.b) FROM t", "'a','(SELECT c FROM u WHERE b = t.b)'\n1,1.5\n2,2.5\nNULL,NULL", DisplayName = "The inner name first")]
    [DataRow("SELECT a, (SELECT b FROM u WHERE c > 2) FROM t", "'a','(SELECT b FROM u WHERE c > 2)'\n1,'y'\n2,'y'\nNULL,'y'", DisplayName = "11: its first row")]
    [DataRow("SELECT a FROM t AS x WHERE EXISTS (SELECT 1 FROM u WHERE u.b = x.b) ORDER BY a DESC", "'a'\n2\n1", DisplayName = "12: EXISTS")]
    [DataRow("SELECT b FROM u WHERE b IN (SELECT b FROM t)", "'b'\n'x'\n'y'", DisplayName = "8: IN (SELECT ...)")]
    [DataRow("SELECT a FROM t WHERE a NOT IN e", "'a'\n1\n2\nNULL", DisplayName = "8: IN table")]
    [DataRow("SELECT * FROM t WHERE (SELECT a) = 1", "'a','b'\n1,'x'")]
    [DataRow("SELECT a AS x FROM t WHERE (SELECT x) = 1", "'x'\n1", DisplayName = "A subquery reaches an outer alias (observed)")]
    [DataRow("SELECT (SELECT x FROM (SELECT t.a AS x)) FROM t", "'(SELECT x FROM (SELECT t.a AS x))'\n1\n2\nNULL", DisplayName = "A FROM subquery of a subquery reaches the outer row")]
    public void Execute_Subquery_ReadsTheOuterRow(string sql, string expected)
    {
        string result = Show(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("SELECT * FROM t WHERE b IN u", "sub-select returns 2 columns - expected 1", DisplayName = "Observed")]
    [DataRow("SELECT * FROM t WHERE b IN nope", "no such table: nope")]
    [DataRow("SELECT a FROM t WHERE a IN foo(1)", "no such table: foo")]
    [DataRow("SELECT (SELECT x) AS x FROM t", "no such column: x", DisplayName = "A result column reaches no alias")]
    [DataRow("SELECT * FROM t WHERE a IN (SELECT a COLLATE foo FROM t)", "no such collation sequence: foo")]
    public void Execute_BadSubquery_IsSqliteError(string sql, string expected)
    {
        string message = ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }

    [TestMethod]
    [DataRow("SELECT count(*) FROM t", SqlCorePlan.GroupingNotSupported)]
    [DataRow("SELECT a FROM t GROUP BY a", SqlCorePlan.GroupingNotSupported)]
    [DataRow("SELECT a FROM t HAVING a", SqlCorePlan.HavingWithoutAggregate, DisplayName = "Observed: no GROUP BY and no aggregate result column")]
    [DataRow("SELECT a FROM t ORDER BY max(a)", "misuse of aggregate: max()", DisplayName = "Observed: an aggregate ORDER BY term alone does not group")]
    [DataRow("SELECT a FROM t GROUP BY a ORDER BY max(a)", SqlCorePlan.GroupingNotSupported)]
    [DataRow("SELECT 1 UNION SELECT 2", SqlSelectExecutor.CompoundNotSupported)]
    [DataRow("WITH c AS (SELECT 1) SELECT * FROM c", SqlSelectExecutor.WithNotSupported)]
    public void Execute_StageNotPluggedIn_IsRefused(string sql, string expected)
    {
        string message = ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }

    [TestMethod]
    [DataRow("SELECT count(*) FROM t", "'count(*)'\n3")]
    [DataRow("SELECT a, count(*) FROM e", "'a','count(*)'\nNULL,0", DisplayName = "No rows: one group of NULLs (observed)")]
    [DataRow("SELECT a, count(*) AS n FROM t ORDER BY n", "'a','n'\n1,3")]
    public void Execute_GroupingStage_GroupsTheRows(string sql, string expected)
    {
        SqlSelectEnvironment environment = Environment() with { Grouping = new FakeGroupingStage() };

        string result = Show(sql, environment);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    public void Execute_CompoundRunner_RunsEachPart()
    {
        SqlSelectEnvironment environment = Environment() with { Compounds = new FakeCompoundRunner() };

        string result = Show("SELECT a FROM t WHERE a = 1 UNION ALL VALUES (5)", environment);

        Assert.AreEqual("'a'\n1\n5", result);
    }

    [TestMethod]
    public void Execute_CommonTableBinder_ServesTheNamedSelects()
    {
        SqlSelectEnvironment environment = Environment() with { CommonTables = new FakeCommonTableBinder() };

        string result = Show("WITH c AS (SELECT b FROM t WHERE a = 2) SELECT c.b, u.c FROM c JOIN u USING (b)", environment);

        Assert.AreEqual("'b','c'\n'y',2.5", result);
    }

    [TestMethod]
    public void Execute_Null_Throws()
    {
        SqlSelectExecutor executor = new(Environment());

        Assert.ThrowsExactly<ArgumentNullException>(() => executor.Execute(null!));
    }

    [TestMethod]
    public void Constructor_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new SqlSelectExecutor(null!));
    }

    [TestMethod]
    public void ToSubqueryResult_Columns_CarryAffinityAndCollation()
    {
        SqlSelectResult result = Run("SELECT s, i + 0, i COLLATE nocase FROM n");

        SqlSubqueryColumnShape[] columns = [.. result.ToSubqueryResult().Columns.Select(column => new SqlSubqueryColumnShape(column.Affinity, column.Collation?.Name))];

        CollectionAssert.AreEqual(
            new[] { new SqlSubqueryColumnShape(SqlAffinity.Text, "NOCASE"), new SqlSubqueryColumnShape(SqlAffinity.None, null), new SqlSubqueryColumnShape(SqlAffinity.Integer, "NOCASE") },
            columns);
    }

    private sealed record SqlSubqueryColumnShape(SqlAffinity Affinity, string? Collation);
}
