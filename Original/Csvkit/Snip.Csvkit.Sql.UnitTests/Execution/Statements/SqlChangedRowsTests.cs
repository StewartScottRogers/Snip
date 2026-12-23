using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Execution.Statements;
using static Snip.Csvkit.Sql.UnitTests.Execution.Statements.StatementScripts;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>
/// RETURNING: sqlite.org <c>lang_returning.html</c>, SQLite 3.50.4 documentation. Rows, names and messages were observed from
/// the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlChangedRowsTests
{
    private const string Table = "CREATE TABLE t(a UNIQUE, b); INSERT INTO t VALUES(1,2),(2,3);";

    [TestMethod]
    [DataRow("INSERT INTO t VALUES(5,6),(7,8) RETURNING *", "5,6\n7,8")]
    [DataRow("INSERT INTO t AS q VALUES(5,6) RETURNING t.a, *", "5,5,6")]
    [DataRow("INSERT INTO t VALUES(1,9),(8,8) ON CONFLICT(a) DO NOTHING RETURNING *", "8,8", DisplayName = "lang_returning: no row for DO NOTHING")]
    [DataRow("INSERT INTO t VALUES(1,9) ON CONFLICT(a) DO UPDATE SET b=excluded.b RETURNING *", "1,9", DisplayName = "lang_returning: the row DO UPDATE updated")]
    [DataRow("INSERT INTO t VALUES(1,9) ON CONFLICT(a) DO UPDATE SET rowid=9 RETURNING rowid, *", "9,1,2")]
    [DataRow("INSERT OR IGNORE INTO t VALUES(1,9) RETURNING *", "")]
    [DataRow("INSERT OR REPLACE INTO t VALUES(1,9) RETURNING *", "1,9")]
    [DataRow("INSERT INTO t VALUES(5,6) RETURNING a, (SELECT count(*) FROM t)", "5,3")]
    [DataRow("INSERT INTO t VALUES(5,6),(6,7) RETURNING a, (SELECT count(*) FROM t)", "5,3\n6,4", DisplayName = "Observed: a subquery sees the rows written so far")]
    [DataRow("INSERT INTO t VALUES(5,6) RETURNING (SELECT max(b) FROM t AS u WHERE u.a = t.a)", "6")]
    [DataRow("UPDATE t SET a=a+10, rowid=rowid+5 RETURNING rowid, *", "6,11,2\n7,12,3")]
    [DataRow("UPDATE t SET b=9 WHERE a=5 RETURNING *", "")]
    [DataRow("DELETE FROM t AS q RETURNING t.a, oid, (SELECT count(*) FROM t)", "1,1,1\n2,2,0", DisplayName = "lang_returning: a deleted row's old values")]
    [DataRow("WITH q AS (SELECT 5 AS v) DELETE FROM t WHERE a=1 RETURNING (SELECT v FROM q)", "5")]
    [DataRow("INSERT INTO t VALUES(5,6) RETURNING a COLLATE zz", "5")]
    public void Add_ChangedRow_GivesItsReturningRow(string sql, string expected)
    {
        string rows = Run(NewDatabaseWithEveryStage(), Table + sql);

        Assert.AreEqual(expected, rows);
    }

    [TestMethod]
    [DataRow("t(A, b)", "a, t.a, \"a\", b AS z, a  +  1", "A|A|A|z|a  +  1")]
    [DataRow("t(a, b)", "*, a, *", "a|b|a|a|b")]
    [DataRow("t(a, b)", "t.oid, _ROWID_, oid+1, rowid AS q", "rowid|rowid|oid+1|q")]
    [DataRow("t(a INTEGER PRIMARY KEY, b)", "rowid, t.oid, _rowid_ AS r, +rowid", "a|a|r|+rowid")]
    [DataRow("t(rowid, b)", "rowid, ROWID", "rowid|rowid")]
    public void Finish_ResultColumns_AreNamedAsSqliteNamesThem(string table, string returning, string expected)
    {
        SqlStatementExecutor database = NewDatabase();
        Run(database, $"CREATE TABLE {table}");

        SqlSelectResult returned = database.Execute(Parse($"INSERT INTO t VALUES(1,2) RETURNING {returning}")[0]).Returned!;

        Assert.AreEqual(expected, string.Join('|', returned.Columns.Select(column => column.Name)));
    }

    [TestMethod]
    [DataRow("INSERT INTO t VALUES(5,6) RETURNING nocol", "no such column: nocol")]
    [DataRow("INSERT INTO t VALUES(5,6) RETURNING max(a), nocol", "no such column: nocol")]
    [DataRow("INSERT INTO t VALUES(5,6) RETURNING a, max(a), count(*)", "misuse of aggregate function max()")]
    [DataRow("INSERT INTO t VALUES(5,6) RETURNING a AS x, x", "no such column: x")]
    [DataRow("INSERT INTO t AS q VALUES(5,6) RETURNING q.a", "no such column: q.a")]
    [DataRow("INSERT INTO t VALUES(5,6) RETURNING main.t.a", "no such column: main.t.a")]
    [DataRow("INSERT INTO t VALUES(5,6) ON CONFLICT(a) DO UPDATE SET b=1 RETURNING excluded.b", "no such column: excluded.b")]
    [DataRow("INSERT INTO t VALUES(5,6) ON CONFLICT(q) DO NOTHING RETURNING zz", "no such column: q")]
    [DataRow("UPDATE t SET a=nocol RETURNING zz", "no such column: nocol")]
    [DataRow("UPDATE t SET a=1 FROM t AS u RETURNING u.a", "no such column: u.a")]
    [DataRow("DELETE FROM t WHERE nocol RETURNING zz", "no such column: nocol")]
    [DataRow("DELETE FROM t AS q RETURNING q.a", "no such column: q.a")]
    public void Plan_BadColumn_IsSqliteErrorAndChangesNothing(string sql, string expected)
    {
        string transcript = Run(Table + sql + "; SELECT * FROM t");

        Assert.AreEqual($"error: {expected}\n1,2\n2,3", transcript);
    }

    /// <summary>Observed: a RETURNING expression that fails on a row undoes the whole statement.</summary>
    [TestMethod]
    public void Add_ExpressionFails_UndoesTheStatement()
    {
        string transcript = Run(Table + "INSERT INTO t VALUES(20,1),(-9223372036854775808,3) RETURNING abs(a); SELECT * FROM t");

        Assert.AreEqual("error: integer overflow\n1,2\n2,3", transcript);
    }

    [TestMethod]
    public void Finish_NoReturning_LeavesNoResult()
    {
        SqlStatementExecutor database = NewDatabase();
        Run(database, Table);

        SqlStatementResult result = database.Execute(Parse("DELETE FROM t")[0]);

        Assert.IsNull(result.Returned);
        Assert.AreEqual(2, result.RowsWritten);
    }
}
