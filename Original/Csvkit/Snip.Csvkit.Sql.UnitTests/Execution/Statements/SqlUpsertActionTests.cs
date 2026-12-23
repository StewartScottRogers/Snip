using static Snip.Csvkit.Sql.UnitTests.Execution.Statements.StatementScripts;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>
/// DO NOTHING and DO UPDATE with <c>excluded.</c>: sqlite.org <c>lang_upsert.html</c>, SQLite 3.50.4 documentation. Rows and
/// messages were observed from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlUpsertActionTests
{
    private const string Table = "CREATE TABLE t(a UNIQUE, b); INSERT INTO t VALUES(1,2);";

    [TestMethod]
    [DataRow(Table + "INSERT INTO t VALUES(1,3) ON CONFLICT DO NOTHING", "1,2")]
    [DataRow(Table + "INSERT INTO t VALUES(1,3) ON CONFLICT(a) DO UPDATE SET b=excluded.b*10+b", "1,32")]
    [DataRow(Table + "INSERT INTO t AS x VALUES(1,3) ON CONFLICT(a) DO UPDATE SET b=x.b+excluded.b", "1,5")]
    [DataRow(Table + "INSERT INTO t VALUES(1,3) ON CONFLICT(a) DO UPDATE SET b=main.t.b+excluded.b", "1,5")]
    [DataRow(Table + "INSERT INTO t VALUES(1,3) ON CONFLICT(a) DO UPDATE SET (a,b)=(SELECT b, excluded.b+a FROM t)", "2,4")]
    [DataRow(Table + "INSERT INTO t VALUES(1,3) ON CONFLICT(a) DO UPDATE SET b=9 WHERE excluded.b>5", "1,2")]
    [DataRow(Table + "INSERT INTO t VALUES(1,6) ON CONFLICT(a) DO UPDATE SET b=9 WHERE excluded.b>5", "1,9")]
    [DataRow(Table + "INSERT INTO t VALUES(1,3),(1,4),(2,5) ON CONFLICT(a) DO UPDATE SET b=b*10+excluded.b", "1,234\n2,5", DisplayName = "Each row meets the table as earlier rows left it")]
    [DataRow(Table + "INSERT INTO t SELECT a, 7 FROM t WHERE true ON CONFLICT(a) DO UPDATE SET b=excluded.b", "1,7")]
    [DataRow(Table + "INSERT INTO t VALUES(1,3) ON CONFLICT(a) DO UPDATE SET b=rowid||excluded.rowid", "1,'12'", DisplayName = "excluded has the rowid the row would have had")]
    [DataRow("CREATE TABLE t(a INTEGER PRIMARY KEY, b); INSERT INTO t VALUES(1,2); INSERT INTO t VALUES(1,5) ON CONFLICT(a) DO UPDATE SET b=excluded.b, a=a+10", "11,5")]
    [DataRow("CREATE TABLE t(a INTEGER PRIMARY KEY, b, c UNIQUE); INSERT INTO t VALUES(1,2,3); INSERT INTO t(b,c) VALUES(1,3) ON CONFLICT(c) DO UPDATE SET b=quote(excluded.a)||quote(excluded.rowid)", "1,'22',3")]
    [DataRow("CREATE TABLE t(a UNIQUE, b TEXT DEFAULT 5); INSERT INTO t VALUES(1,2); INSERT INTO t(a) VALUES(1) ON CONFLICT(a) DO UPDATE SET b=typeof(excluded.b)||excluded.b", "1,'text5'", DisplayName = "excluded has defaults and affinities")]
    [DataRow("CREATE TABLE t(a UNIQUE, b NOT NULL ON CONFLICT REPLACE DEFAULT 7); INSERT INTO t VALUES(1,2); INSERT INTO t VALUES(1,NULL) ON CONFLICT(a) DO UPDATE SET b=excluded.b", "1,7")]
    public void Take_Conflict_ActsOnTheRowInTheWay(string sql, string expected)
    {
        string rows = Run(sql + "; SELECT * FROM t");

        Assert.AreEqual(expected, rows);
    }

    [TestMethod]
    public void Take_TableNamedExcluded_ReadsTheRowInTheWay()
    {
        string rows = Run("CREATE TABLE excluded(a UNIQUE, b); INSERT INTO excluded VALUES(1,2); INSERT INTO excluded VALUES(1,3) ON CONFLICT(a) DO UPDATE SET b=excluded.b+10; SELECT * FROM excluded");

        Assert.AreEqual("1,12", rows);
    }

    [TestMethod]
    [DataRow("b=excluded.zz", "no such column: excluded.zz")]
    [DataRow("b=main.excluded.b", "no such column: main.excluded.b")]
    [DataRow("zz=1", "no such column: zz")]
    [DataRow("b=nocol, zz=1", "no such column: nocol")]
    [DataRow("b=nofn(1)", "no such function: nofn")]
    [DataRow("b=count(*)", "misuse of aggregate function count()")]
    [DataRow("b=1 WHERE nocol", "no such column: nocol")]
    [DataRow("(a,b)=(1,2,3)", "2 columns assigned 3 values")]
    public void New_BadUpdate_IsSqliteError(string updates, string expected)
    {
        string error = ErrorOf(Table + "INSERT INTO t VALUES(5,3) ON CONFLICT(a) DO UPDATE SET " + updates);

        Assert.AreEqual(expected, error);
    }

    [TestMethod]
    public void New_AliasedTable_IsNotNamedByItsName()
    {
        string error = ErrorOf(Table + "INSERT INTO t AS x VALUES(1,3) ON CONFLICT(a) DO UPDATE SET b=t.b");

        Assert.AreEqual("no such column: t.b", error);
    }

    /// <summary>lang_upsert: the update resolves its own conflicts with ABORT, whatever the INSERT or the constraint says.</summary>
    [TestMethod]
    [DataRow("a PRIMARY KEY, b, c UNIQUE", "INSERT OR IGNORE INTO t VALUES(8,8,8),(1,9,6)", "c=excluded.c", "UNIQUE constraint failed: t.c")]
    [DataRow("a PRIMARY KEY, b, c UNIQUE", "INSERT OR REPLACE INTO t VALUES(8,8,8),(1,9,6)", "c=excluded.c", "UNIQUE constraint failed: t.c")]
    [DataRow("a PRIMARY KEY, b, c UNIQUE", "INSERT OR FAIL INTO t VALUES(8,8,8),(1,9,6)", "c=excluded.c", "UNIQUE constraint failed: t.c")]
    [DataRow("a PRIMARY KEY, b, c UNIQUE ON CONFLICT REPLACE", "INSERT INTO t VALUES(8,8,8),(1,9,9)", "c=6", "UNIQUE constraint failed: t.c")]
    [DataRow("a PRIMARY KEY, b NOT NULL ON CONFLICT IGNORE, c", "INSERT INTO t VALUES(8,8,8),(1,9,9)", "b=NULL", "NOT NULL constraint failed: t.b")]
    [DataRow("a INTEGER PRIMARY KEY, b, c", "INSERT INTO t VALUES(8,8,8),(1,9,9)", "a=NULL", "datatype mismatch")]
    public void Take_UpdateBreaksAConstraint_UndoesTheStatement(string columns, string insert, string update, string expected)
    {
        string transcript = Run($"CREATE TABLE t({columns}); INSERT INTO t VALUES(1,2,3),(4,5,6); {insert} ON CONFLICT(a) DO UPDATE SET {update}; SELECT * FROM t");

        Assert.AreEqual($"error: {expected}\n1,2,3\n4,5,6", transcript);
    }

    [TestMethod]
    [DataRow("INSERT INTO t VALUES(1,3),(1,4),(2,5) ON CONFLICT(a) DO UPDATE SET b=excluded.b", "0 1 3", DisplayName = "Each update counts, of one row too")]
    [DataRow("INSERT INTO t VALUES(1,3),(2,5) ON CONFLICT(a) DO NOTHING", "0 1 1")]
    [DataRow("INSERT INTO t VALUES(1,3) ON CONFLICT(a) DO UPDATE SET b=9 WHERE 0", "0 1 0")]
    public void Take_Upsert_CountsRowsWritten(string sql, string expected)
    {
        string changes = Changes(Table + sql);

        Assert.AreEqual(expected, changes);
    }

    [TestMethod]
    public void Take_With_ReachesTheUpdate()
    {
        string rows = Run(NewDatabaseWithEveryStage(), Table + "WITH q AS (SELECT 5 AS v) INSERT INTO t SELECT 1, v FROM q WHERE 1 ON CONFLICT(a) DO UPDATE SET b=(SELECT v FROM q)+1; SELECT * FROM t");

        Assert.AreEqual("1,6", rows);
    }
}
