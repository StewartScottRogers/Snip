using static Snip.Csvkit.Sql.UnitTests.Execution.Statements.StatementScripts;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>
/// <c>UPDATE ... FROM</c>: sqlite.org <c>lang_update.html</c> section 2.2, SQLite 3.50.4 documentation. Rows and messages were
/// observed from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlUpdateFromRunTests
{
    private const string Tables = "CREATE TABLE t(a, b); INSERT INTO t VALUES(1,0),(2,0); CREATE TABLE u(c, d); INSERT INTO u VALUES(1,'x'),(2,'y');";

    [TestMethod]
    [DataRow("UPDATE t SET b=d FROM u WHERE a=c", "1,'x'\n2,'y'")]
    [DataRow("UPDATE t SET b=d FROM u WHERE a=c AND d='y'", "1,0\n2,'y'", DisplayName = "A row no joined row matches stays")]
    [DataRow("UPDATE t SET b=d FROM u", "1,'y'\n2,'y'", DisplayName = "Observed: the last of several joined rows")]
    [DataRow("UPDATE t SET (a,b)=(d,c) FROM u WHERE a=c", "'x',1\n'y',2")]
    [DataRow("UPDATE t SET (a,b)=(SELECT d,c) FROM u WHERE a=c", "'x',1\n'y',2")]
    [DataRow("UPDATE t SET b=d, b=c FROM u WHERE a=c", "1,1\n2,2")]
    [DataRow("UPDATE t SET b=main.t.a+main.u.c FROM u WHERE t.a=u.c", "1,2\n2,4")]
    [DataRow("UPDATE t SET b=x.b+1 FROM t AS x WHERE t.a=x.a", "1,1\n2,1")]
    [DataRow("UPDATE t AS x SET b=t.a+5 FROM t WHERE t.a=x.a", "1,6\n2,7")]
    [DataRow("UPDATE t SET b=c FROM u AS t WHERE a=c", "1,1\n2,2", DisplayName = "Another table may take the target's name")]
    [DataRow("UPDATE t SET b=7 FROM (SELECT 1) AS t", "1,7\n2,7")]
    [DataRow("UPDATE t SET b=v FROM (SELECT 1 AS k, 'p' AS v UNION ALL SELECT 1, 'q') WHERE a=k", "1,'q'\n2,0")]
    [DataRow("WITH q(k, v) AS (VALUES(1,'one')) UPDATE t SET b=v FROM q WHERE a=k", "1,'one'\n2,0")]
    [DataRow("WITH t AS (SELECT 7 AS k) UPDATE t SET b=k FROM t", "1,7\n2,7", DisplayName = "A WITH table may take the target's name")]
    [DataRow("UPDATE t SET b=rowid*10 FROM (SELECT 1)", "1,10\n2,20")]
    [DataRow("UPDATE t SET b=1 FROM u WHERE t.rowid=2", "1,0\n2,1")]
    [DataRow("UPDATE t SET b=u.rowid*10 FROM u WHERE t.rowid=u.rowid", "1,10\n2,20", DisplayName = "A FROM table's rowid")]
    [DataRow("UPDATE t SET b=(SELECT u.oid) FROM u WHERE a=c", "1,1\n2,2")]
    [DataRow("UPDATE t SET b=x.rowid FROM t AS x WHERE x.rowid=2", "1,2\n2,2")]
    [DataRow("UPDATE t AS y SET b=y._rowid_+5 FROM u", "1,6\n2,7")]
    [DataRow("CREATE TABLE w(rowid); INSERT INTO w VALUES('real'); UPDATE t SET b=rowid FROM w", "1,'real'\n2,'real'", DisplayName = "A FROM column named rowid wins")]
    [DataRow("CREATE TABLE k(id INTEGER PRIMARY KEY, v); INSERT INTO k(id) VALUES(5),(9); UPDATE k SET v=k.rowid||t.rowid FROM t WHERE t.oid=2 RETURNING *", "5,'52'\n9,'92'\n1,0\n2,0")]
    [DataRow("CREATE TABLE w(e); INSERT INTO w VALUES(1); UPDATE t SET b=w.rowid FROM u LEFT JOIN w ON w.rowid=u.rowid WHERE a=c", "1,1\n2,NULL")]
    [DataRow("CREATE TABLE w(e, f); INSERT INTO w VALUES('x',10); UPDATE t SET b=f FROM u LEFT JOIN w ON d=e WHERE a=c", "1,10\n2,NULL")]
    [DataRow("CREATE TABLE w(c, f); INSERT INTO w VALUES(1,10); UPDATE t SET b=f FROM u NATURAL JOIN w WHERE a=c", "1,10\n2,0")]
    [DataRow("DELETE FROM u; UPDATE t SET b=1 FROM u", "1,0\n2,0")]
    public void Changes_JoinedRows_UpdateEachRowOnce(string sql, string expected)
    {
        string rows = Run(NewDatabaseWithEveryStage(), Tables + sql + "; SELECT * FROM t");

        Assert.AreEqual(expected, rows);
    }

    [TestMethod]
    public void Changes_OrReplace_SkipsARowAlreadyDeleted()
    {
        string rows = Run("CREATE TABLE t(a UNIQUE, b); INSERT INTO t VALUES(1,0),(2,0),(3,0); CREATE TABLE u(c, d); INSERT INTO u VALUES(2,1),(3,9); UPDATE OR REPLACE t SET a=d FROM u WHERE a=c RETURNING *");

        Assert.AreEqual("1,0\n9,0", rows);
    }

    [TestMethod]
    [DataRow("UPDATE t SET b=1 FROM nope", "no such table: nope")]
    [DataRow("UPDATE t SET zz=1 FROM nope", "no such column: zz", DisplayName = "The columns set come first")]
    [DataRow("UPDATE t SET zz=nocol FROM u", "no such column: zz")]
    [DataRow("UPDATE t SET c=1 FROM u", "no such column: c", DisplayName = "Only the target's columns can be set")]
    [DataRow("UPDATE t SET (a,b)=(1,2,3) FROM nope", "2 columns assigned 3 values")]
    [DataRow("UPDATE t SET b=nocol FROM u WHERE nocol2", "no such column: nocol")]
    [DataRow("UPDATE t SET b=1 FROM u WHERE nocol2", "no such column: nocol2")]
    [DataRow("UPDATE t SET b=1 FROM u WHERE count(*)", "misuse of aggregate function count()")]
    [DataRow("UPDATE t SET b=1 FROM u JOIN u AS w ON n1 WHERE n2", "no such column: n1")]
    [DataRow("UPDATE t SET b=1 FROM u JOIN u AS w ON t.a=1", "no such column: t.a", DisplayName = "ON does not see the target")]
    [DataRow("UPDATE t SET b=1 FROM (SELECT t.a)", "no such column: t.a", DisplayName = "Nor does a subquery")]
    [DataRow("UPDATE t SET b=1 FROM u WHERE rowid=2", "ambiguous column name: rowid")]
    [DataRow("UPDATE t SET b=1 FROM u JOIN u AS w ON rowid=1", "ambiguous column name: rowid")]
    [DataRow("UPDATE t SET b=1 FROM u JOIN u AS w ON t.rowid=1", "no such column: t.rowid")]
    [DataRow("UPDATE t SET b=x.rowid FROM (SELECT 1) AS x", "no such column: x.rowid")]
    [DataRow("UPDATE t SET b=1 FROM u CROSS JOIN u AS u", "ambiguous column name: main.u.c")]
    [DataRow("UPDATE t SET b=a FROM t AS x", "ambiguous column name: a")]
    [DataRow("UPDATE t SET b=t.a FROM t", "ambiguous column name: t.a")]
    [DataRow("UPDATE t SET b=1 FROM T", "target object/alias may not appear in FROM clause: t")]
    [DataRow("UPDATE t AS x SET b=1 FROM t AS x", "target object/alias may not appear in FROM clause: x")]
    [DataRow("UPDATE t SET b=7 FROM u JOIN t", "target object/alias may not appear in FROM clause: t")]
    [DataRow("UPDATE t SET b=1 FROM main.t", "target object/alias may not appear in FROM clause: t")]
    [DataRow("WITH q AS (SELECT 1) UPDATE t SET b=1 FROM t", "target object/alias may not appear in FROM clause: t")]
    [DataRow("UPDATE t SET b=1 FROM t RETURNING nocol", "target object/alias may not appear in FROM clause: t")]
    public void New_BadStatement_IsSqliteError(string sql, string expected)
    {
        string error = ErrorOf(NewDatabaseWithEveryStage(), Tables + sql);

        Assert.AreEqual(expected, error);
    }

    [TestMethod]
    public void New_SameNameInAnotherSchema_IsAnotherTable()
    {
        string rows = Run("CREATE TEMP TABLE t(a, b); CREATE TABLE main.t(a, b); INSERT INTO t VALUES(1,0); INSERT INTO main.t VALUES(1,0); UPDATE t SET b=1 FROM main.t; SELECT * FROM t");

        Assert.AreEqual("1,1", rows);
    }
}
