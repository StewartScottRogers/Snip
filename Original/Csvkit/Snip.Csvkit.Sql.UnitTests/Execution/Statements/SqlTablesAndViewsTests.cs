using static Snip.Csvkit.Sql.UnitTests.Execution.Statements.StatementScripts;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>Reading views, and trying to write to one. Every row was observed from the sqlite3 3.50.4 shell.</summary>
[TestClass]
public sealed class SqlTablesAndViewsTests
{
    private const string T = "CREATE TABLE t(a INT, b TEXT COLLATE NOCASE); INSERT INTO t VALUES(1,'x'),(3,'y'); ";

    [TestMethod]
    [DataRow(T + "CREATE VIEW v AS SELECT a, b, a+1 AS c FROM t WHERE a > 1; SELECT * FROM v; SELECT c, count(*) FROM v GROUP BY c", "3,'y',4\n4,1")]
    [DataRow(T + "CREATE VIEW v AS SELECT * FROM t; CREATE VIEW w AS SELECT a FROM v WHERE b = 'X'; SELECT * FROM w", "1", DisplayName = "A view over a view")]
    [DataRow(T + "CREATE VIEW v AS SELECT a, b, b||'' AS c FROM t; SELECT b='X', a='1', c='X' FROM v LIMIT 1", "1,1,0", DisplayName = "Its columns keep affinity and collation")]
    [DataRow(T + "CREATE VIEW v AS SELECT a FROM t; SELECT x.a FROM v x LEFT JOIN t y ON x.a = y.a WHERE y.a IN v ORDER BY 1 DESC", "3\n1")]
    [DataRow(T + "CREATE VIEW v AS SELECT a FROM t; SELECT (SELECT max(a) FROM v), a FROM t", "3,1\n3,3")]
    [DataRow(T + "CREATE VIEW v AS SELECT a FROM t; INSERT INTO t(a) SELECT a+10 FROM v; DELETE FROM t WHERE a-10 IN v; SELECT * FROM v", "1\n3", DisplayName = "It shows each change")]
    [DataRow(T + "CREATE VIEW v AS SELECT a FROM t; CREATE TABLE u AS SELECT * FROM v; SELECT sql FROM sqlite_schema WHERE name = 'u'", "'CREATE TABLE u(a INT)'")]
    [DataRow("CREATE VIEW v AS SELECT random() r; SELECT x.r = y.r FROM v x, v y", "1", DisplayName = "One run serves both")]
    [DataRow("CREATE VIEW v AS SELECT 1 a; SELECT * FROM v JOIN v AS w USING(a)", "1")]
    [DataRow("CREATE VIEW v AS WITH c AS (SELECT 5) SELECT * FROM c; SELECT * FROM v", "5")]
    [DataRow("CREATE VIEW v AS WITH v AS (SELECT 7) SELECT * FROM v; SELECT * FROM v", "7")]
    [DataRow("CREATE VIEW v AS WITH q AS (SELECT * FROM r), r AS (SELECT 3 z) SELECT * FROM q WHERE z IN (SELECT z FROM R); SELECT * FROM v", "3")]
    [DataRow("CREATE VIEW v AS WITH q AS (SELECT 1 FROM v) SELECT 1 a; SELECT * FROM v", "1", DisplayName = "What nothing reads is no circle")]
    [DataRow("CREATE VIEW v AS SELECT 1 a; WITH v AS (SELECT 7) SELECT * FROM v; WITH v AS (SELECT * FROM main.v) SELECT * FROM v", "7\n1")]
    [DataRow("CREATE VIEW v AS SELECT 1 UNION SELECT 2 ORDER BY 1 DESC LIMIT 1; SELECT * FROM v", "2")]
    [DataRow("CREATE VIEW v AS SELECT count(*) FROM sqlite_schema; SELECT * FROM v", "1")]
    [DataRow("CREATE VIEW v(a, a) AS SELECT 1, 2; SELECT a, \"a:1\" FROM v", "1,2", DisplayName = "Repeated names")]
    public void Select_View_ReadsItsSelect(string sql, string expected)
    {
        string transcript = Run(NewDatabaseWithEveryStage(), sql);

        Assert.AreEqual(expected, transcript);
    }

    /// <summary>The names <c>pragma_table_info</c> showed, read here from the text of a table made from the view.</summary>
    [TestMethod]
    [DataRow("mixed, MIXED+1, mixed COLLATE nocase, T.MIXED", "Mixed|MIXED+1|Mixed:1|Mixed:2")]
    [DataRow("mixed AS m, 'a', true, \"Mixed\", -mixed, count(*)", "m|'a'|column3|Mixed|-mixed|count(*)")]
    public void Select_ViewColumns_AreNamedAsDeclared(string columns, string expected)
    {
        Sql.Session.SqlSession session = Session.SessionQueries.NewSession("CREATE TABLE t(Mixed)", $"CREATE VIEW v AS SELECT {columns} FROM t");

        Assert.AreEqual(expected, string.Join('|', session.Execute("SELECT * FROM v").ColumnNames));
    }

    [TestMethod]
    [DataRow("CREATE TABLE t(a); INSERT INTO t VALUES('main'); CREATE VIEW v AS SELECT * FROM t; CREATE TEMP TABLE t(a); INSERT INTO temp.t VALUES('temp'); CREATE TEMP VIEW w AS SELECT * FROM t; SELECT * FROM v; SELECT * FROM w", "'main'\n'temp'")]
    [DataRow("CREATE TEMP VIEW v AS SELECT * FROM main.t; CREATE TABLE t(a); INSERT INTO t VALUES(3); SELECT * FROM v", "3")]
    [DataRow("CREATE VIEW w AS SELECT 1 a; CREATE TEMP VIEW w AS SELECT 2 a; CREATE VIEW v AS SELECT * FROM w; SELECT * FROM v", "1")]
    [DataRow("CREATE VIEW w AS SELECT 1 a; CREATE TEMP VIEW v AS SELECT * FROM w; SELECT * FROM v", "1")]
    public void Select_ViewInASchema_ReadsItsOwnSchema(string sql, string expected)
    {
        string transcript = Run(NewDatabaseWithEveryStage(), sql);

        Assert.AreEqual(expected, transcript);
    }

    [TestMethod]
    [DataRow("CREATE VIEW v AS SELECT nope; SELECT * FROM v", "no such column: nope")]
    [DataRow("CREATE VIEW v AS SELECT * FROM nope; SELECT * FROM v", "no such table: main.nope")]
    [DataRow("CREATE VIEW v AS SELECT 1 WHERE 1 IN nope; SELECT * FROM v", "no such table: main.nope")]
    [DataRow("CREATE VIEW v AS WITH q AS (SELECT * FROM nope) SELECT * FROM q; SELECT * FROM v", "no such table: main.nope")]
    [DataRow("CREATE VIEW v AS WITH q AS (SELECT 1) SELECT * FROM main.q; SELECT * FROM v", "no such table: main.q")]
    [DataRow("CREATE VIEW v AS SELECT * FROM f(1); SELECT * FROM v", "no such table: main.f")]
    [DataRow("CREATE TEMP VIEW v AS SELECT * FROM nope; SELECT * FROM v", "no such table: nope")]
    [DataRow("CREATE TEMP TABLE z(a); CREATE VIEW v AS SELECT * FROM z; SELECT * FROM v", "no such table: main.z")]
    [DataRow("CREATE TEMP TABLE z(a); CREATE VIEW v AS SELECT * FROM sqlite_temp_schema; SELECT * FROM v", "no such table: main.sqlite_temp_schema")]
    [DataRow("CREATE VIEW v AS SELECT * FROM c; WITH c AS (SELECT 7) SELECT * FROM v", "no such table: main.c")]
    [DataRow("CREATE TABLE t(x); INSERT INTO t VALUES(1); CREATE VIEW v AS SELECT x AS y; SELECT (SELECT y FROM v) FROM t", "no such column: x")]
    [DataRow("CREATE VIEW v(a, b) AS SELECT 1; SELECT * FROM v", "expected 2 columns for 'v' but got 1")]
    [DataRow("CREATE VIEW v(a) AS SELECT 1, 2; SELECT 1 FROM v", "expected 1 columns for 'v' but got 2")]
    [DataRow("CREATE VIEW v(p) AS SELECT 1 a; SELECT a FROM v", "no such column: a")]
    [DataRow("CREATE VIEW v AS SELECT 1 a; SELECT * FROM temp.v", "no such table: temp.v")]
    [DataRow("CREATE VIEW v AS SELECT 1 a; SELECT a FROM v, v", "ambiguous column name: a")]
    [DataRow("CREATE VIEW v AS SELECT 1 COLLATE nope; SELECT * FROM v", "no such collation sequence: nope")]
    [DataRow("CREATE VIEW v AS SELECT 1 a; CREATE VIEW w AS SELECT a FROM v; DROP VIEW v; SELECT * FROM w", "no such table: main.v")]
    public void Select_ViewThatCannotRun_IsSqliteError(string sql, string expected)
    {
        string error = ErrorOf(NewDatabaseWithEveryStage(), sql);

        Assert.AreEqual(expected, error);
    }

    [TestMethod]
    [DataRow("CREATE VIEW V AS SELECT 1 a; INSERT INTO v VALUES(1)", "cannot modify V because it is a view")]
    [DataRow("CREATE VIEW v AS SELECT 1 a; INSERT INTO v(nope) SELECT * FROM nope", "cannot modify v because it is a view")]
    [DataRow("CREATE VIEW v AS SELECT 1 a; REPLACE INTO v VALUES(1)", "cannot modify v because it is a view")]
    [DataRow("CREATE VIEW v AS SELECT 1 a; UPDATE main.v SET nope = 1 WHERE zz", "cannot modify v because it is a view")]
    [DataRow("CREATE VIEW v(a, b) AS SELECT 1; DELETE FROM v", "cannot modify v because it is a view")]
    [DataRow("CREATE TEMP VIEW v AS SELECT 1 a; CREATE TABLE v(a); DELETE FROM v", "cannot modify v because it is a view")]
    [DataRow("CREATE VIEW v AS SELECT * FROM nope; DELETE FROM v", "no such table: main.nope")]
    [DataRow("CREATE VIEW v AS SELECT * FROM v; INSERT INTO v VALUES(1)", "view v is circularly defined")]
    [DataRow("CREATE TABLE t(a); INSERT INTO t VALUES(-9223372036854775807-1); CREATE VIEW v AS SELECT abs(a) FROM t; DELETE FROM v", "cannot modify v because it is a view", DisplayName = "No row is read")]
    [DataRow("CREATE TABLE t(a); CREATE VIEW v AS SELECT (SELECT nope FROM t) FROM t WHERE 0; DELETE FROM v", "no such column: nope", DisplayName = "A subquery no row would run is compiled")]
    [DataRow("CREATE TABLE t(a); CREATE VIEW v AS SELECT x.a FROM t x JOIN t y ON x.a = y.a WHERE y.a > 1; DELETE FROM v", "cannot modify v because it is a view")]
    [DataRow("CREATE TABLE t(a); CREATE VIEW v AS SELECT x.a FROM t x JOIN t y ON x.a IN (SELECT nope FROM t); DELETE FROM v", "no such column: nope")]
    [DataRow("CREATE TABLE t(a); CREATE VIEW v AS SELECT a FROM t WHERE a IN (SELECT z FROM nope); DELETE FROM v", "no such table: main.nope")]
    [DataRow("CREATE VIEW w(x, y) AS SELECT 1; CREATE VIEW v AS SELECT x, y FROM w; DELETE FROM v", "cannot modify v because it is a view", DisplayName = "PRAGMA table_info lists such a view's columns too")]
    [DataRow("CREATE VIEW w(x) AS SELECT 1; CREATE VIEW v AS SELECT y FROM w; DELETE FROM v", "no such column: y")]
    [DataRow("CREATE VIEW w AS SELECT 1 a; CREATE VIEW v AS SELECT nope FROM w; DELETE FROM v", "no such column: nope")]
    public void Write_View_IsRefused(string sql, string expected)
    {
        string error = ErrorOf(NewDatabaseWithEveryStage(), sql);

        Assert.AreEqual(expected, error);
    }
}
