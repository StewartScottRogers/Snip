using Snip.Csvkit.Sql.Execution.Compound;
using static Snip.Csvkit.Sql.UnitTests.Execution.Compound.CompoundQueries;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Compound;

/// <summary>
/// Ordinary common table expressions: sqlite.org <c>lang_with.html</c> section 2 (a WITH clause's tables, read like
/// views for one statement, by joins and subqueries, correlated or not; MATERIALIZED is a hint), SQLite 3.50.4
/// documentation; rows and messages observed from the sqlite3 3.50.4 shell over <see cref="CompoundQueries"/>: one
/// never read is never run, one may read those before or after it, and its name hides a table's but not
/// <c>main.name</c>.
/// </summary>
[TestClass]
public sealed class SqlCommonTablesTests
{
    [TestMethod]
    [DataRow("WITH c AS (SELECT a FROM t WHERE a > 1) SELECT * FROM c", "'a'\n3\n2")]
    [DataRow("WITH c AS (SELECT a FROM t WHERE a > 1) SELECT x.a, y.a FROM c AS x JOIN c AS y ON y.a <> x.a", "'a','a'\n3,2\n2,3")]
    [DataRow("WITH c AS (SELECT a FROM t WHERE a > 1) SELECT (SELECT count(*) FROM c), (SELECT max(a) FROM c)", "'(SELECT count(*) FROM c)','(SELECT max(a) FROM c)'\n2,3")]
    [DataRow("WITH c(p, q) AS (SELECT a, b FROM t WHERE a = 1) SELECT * FROM c", "'p','q'\n1,'a'\n1,'a'\n1.0,'z'")]
    [DataRow("WITH c(p, q) AS (SELECT a FROM t) SELECT 1", "'1'\n1")]
    [DataRow("WITH c AS (SELECT * FROM nosuch) SELECT 1", "'1'\n1")]
    [DataRow("WITH a1 AS (SELECT * FROM b1), b1 AS (SELECT 1 AS z) SELECT * FROM a1", "'z'\n1")]
    [DataRow("WITH t AS (SELECT 9 AS a) SELECT * FROM t", "'a'\n9")]
    [DataRow("WITH t AS (SELECT 9 AS a) SELECT * FROM main.t WHERE a = 3", "'a','b'\n3,'c'")]
    [DataRow("WITH c AS (SELECT 1 AS a, 2 AS a) SELECT * FROM c", "'a','a:1'\n1,2")]
    [DataRow("WITH C AS (SELECT 1 AS z) SELECT * FROM c", "'z'\n1")]
    [DataRow("SELECT (WITH c AS (SELECT o.a * 10 AS z) SELECT z FROM c) FROM t AS o", "'(WITH c AS (SELECT o.a * 10 AS z) SELECT z FROM c)'\n30\n10\n20\n10\nNULL\n10.0")]
    [DataRow("WITH c AS (SELECT 1 AS z) SELECT * FROM (WITH c AS (SELECT 2 AS z) SELECT * FROM c), c", "'z','z'\n2,1")]
    [DataRow("WITH c AS (SELECT 1 AS z) SELECT * FROM c UNION ALL SELECT z + 1 FROM c", "'z'\n1\n2")]
    [DataRow("WITH c AS (SELECT x FROM u) SELECT a FROM t WHERE a IN c", "'a'\n1\n2\n1\n1.0")]
    [DataRow("WITH c AS (SELECT 1 AS z), d AS (SELECT z + 1 AS z FROM c) SELECT * FROM d, c", "'z','z'\n2,1")]
    [DataRow("WITH c AS MATERIALIZED (SELECT 1 AS z) SELECT * FROM c", "'z'\n1")]
    [DataRow("WITH c(k) AS (SELECT a FROM t WHERE a > 1) SELECT c.k, c.* FROM c", "'k','k'\n3,3\n2,2")]
    [DataRow("WITH c AS (SELECT b COLLATE NOCASE AS k FROM t) SELECT k FROM c WHERE k = 'b'", "'k'\n'B'")]
    [DataRow("WITH c AS (VALUES (1, 2)) SELECT * FROM c", "'column1','column2'\n1,2")]
    [DataRow("WITH c AS (SELECT a, count(*) AS n FROM t GROUP BY a) SELECT * FROM c WHERE n > 1", "'a','n'\n1,3")]
    [DataRow("WITH c AS (SELECT 1 AS z) SELECT * FROM c UNION SELECT 2 ORDER BY 1 DESC", "'z'\n2\n1")]
    public void Bind_WithClause_ServesItsTables(string sql, string expected)
    {
        string result = Show(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("WITH c(p, q) AS (SELECT a FROM t) SELECT * FROM c", "table c has 1 values for 2 columns")]
    [DataRow("WITH c(p) AS (SELECT a, b FROM t) SELECT * FROM c", "table c has 2 values for 1 columns")]
    [DataRow("WITH c AS (SELECT * FROM nosuch) SELECT * FROM c", "no such table: nosuch")]
    [DataRow("WITH c AS (SELECT * FROM c) SELECT * FROM c", "circular reference: c")]
    [DataRow("WITH c AS (SELECT * FROM d), d AS (SELECT * FROM c) SELECT * FROM c", "circular reference: c")]
    [DataRow("WITH c AS (SELECT a FROM t), d AS (SELECT a FROM t) SELECT * FROM c, d WHERE a = 1", "ambiguous column name: a")]
    public void Bind_BadCommonTable_IsSqliteError(string sql, string expected)
    {
        string message = ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }

    [TestMethod]
    public void Bind_NullArgument_Throws()
    {
        SqlCommonTableBinder binder = new();

        Assert.ThrowsExactly<ArgumentNullException>(() => binder.Bind(null!, null!, null));
    }
}
