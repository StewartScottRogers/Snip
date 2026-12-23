using static Snip.Csvkit.Sql.UnitTests.Execution.Statements.StatementScripts;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>
/// Which ON CONFLICT clause acts: sqlite.org <c>lang_upsert.html</c>, SQLite 3.50.4 documentation. The order constraints
/// are checked in was observed from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlUpsertPlanTests
{
    private const string TwoKeys = "CREATE TABLE t(a PRIMARY KEY, b, c UNIQUE); INSERT INTO t VALUES(1,2,3),(4,5,6);";
    private const string RowIdAndKey = "CREATE TABLE t(a INTEGER PRIMARY KEY, b, c UNIQUE); INSERT INTO t VALUES(1,2,3),(4,5,6);";
    private const string ThreeKeys = "CREATE TABLE t(a UNIQUE, b, c UNIQUE, d UNIQUE); INSERT INTO t VALUES(1,2,3,3),(4,5,6,6),(7,7,7,7);";

    [TestMethod]
    [DataRow(TwoKeys + "INSERT INTO t VALUES(1,9,6) ON CONFLICT(a) DO UPDATE SET b='a' ON CONFLICT(c) DO UPDATE SET b='c'", "1,'a',3\n4,5,6", DisplayName = "The clauses' order is the order of checking")]
    [DataRow(TwoKeys + "INSERT INTO t VALUES(1,9,6) ON CONFLICT(c) DO UPDATE SET b='c' ON CONFLICT(a) DO UPDATE SET b='a'", "1,2,3\n4,'c',6")]
    [DataRow(TwoKeys + "INSERT INTO t VALUES(1,9,6) ON CONFLICT(a) DO NOTHING", "1,2,3\n4,5,6", DisplayName = "A constraint with a clause is checked before one without")]
    [DataRow(TwoKeys + "INSERT INTO t VALUES(1,9,6) ON CONFLICT(a) DO UPDATE SET b='a' ON CONFLICT DO NOTHING", "1,'a',3\n4,5,6")]
    [DataRow(TwoKeys + "INSERT INTO t VALUES(7,9,6) ON CONFLICT(a) DO UPDATE SET b='a' ON CONFLICT DO UPDATE SET b='any'", "1,2,3\n4,'any',6")]
    [DataRow(TwoKeys + "INSERT INTO t VALUES(1,9,6) ON CONFLICT DO UPDATE SET b='any'", "1,2,3\n4,'any',6", DisplayName = "Without a target, the newest constraint first")]
    [DataRow(RowIdAndKey + "INSERT INTO t VALUES(1,9,6) ON CONFLICT DO UPDATE SET b='any'", "1,'any',3\n4,5,6", DisplayName = "Without a target, the rowid first")]
    [DataRow(RowIdAndKey + "INSERT INTO t VALUES(1,9,6) ON CONFLICT(c) DO UPDATE SET b='c'", "1,2,3\n4,'c',6")]
    [DataRow(RowIdAndKey + "INSERT INTO t VALUES(1,9,6) ON CONFLICT(a) DO UPDATE SET b='a' ON CONFLICT(c) DO UPDATE SET b='c'", "1,'a',3\n4,5,6")]
    [DataRow(TwoKeys + "INSERT INTO t VALUES(1,9,8) ON CONFLICT(a) DO UPDATE SET b='first' ON CONFLICT(a) DO UPDATE SET b='second'", "1,'first',3\n4,5,6")]
    [DataRow(ThreeKeys + "INSERT INTO t VALUES(1,9,6,7) ON CONFLICT(c) DO UPDATE SET b='c'", "1,2,3,3\n4,'c',6,6\n7,7,7,7")]
    [DataRow(TwoKeys + "INSERT OR REPLACE INTO t VALUES(7,9,6) ON CONFLICT(a) DO UPDATE SET b='u'", "1,2,3\n7,9,6", DisplayName = "OR resolves what has no clause")]
    [DataRow(TwoKeys + "INSERT OR REPLACE INTO t VALUES(1,9,6) ON CONFLICT(c) DO UPDATE SET b='u'", "1,2,3\n4,'u',6")]
    [DataRow("CREATE TABLE t(a PRIMARY KEY, b, c UNIQUE ON CONFLICT REPLACE); INSERT INTO t VALUES(1,2,3),(4,5,6); INSERT INTO t VALUES(1,9,6) ON CONFLICT(c) DO UPDATE SET b='c'", "1,2,3\n4,'c',6", DisplayName = "A clause wins over the constraint's ON CONFLICT")]
    [DataRow("CREATE TABLE t(a PRIMARY KEY, b, c UNIQUE ON CONFLICT REPLACE); INSERT INTO t VALUES(1,2,3),(4,5,6); INSERT INTO t VALUES(1,9,6) ON CONFLICT DO UPDATE SET b='u'", "1,'u',3\n4,5,6")]
    [DataRow("CREATE TABLE t(a, b); INSERT INTO t(rowid, a) VALUES(1,2); INSERT INTO t(rowid, a) VALUES(1,5) ON CONFLICT DO NOTHING", "2,NULL")]
    [DataRow("CREATE TABLE t(a UNIQUE); INSERT INTO t VALUES(NULL); INSERT INTO t VALUES(NULL) ON CONFLICT(a) DO NOTHING", "NULL\nNULL", DisplayName = "NULL never conflicts")]
    public void Clauses_Conflict_TheFirstToFailActs(string sql, string expected)
    {
        string rows = Run(sql + "; SELECT * FROM t");

        Assert.AreEqual(expected, rows);
    }

    [TestMethod]
    [DataRow(TwoKeys + "INSERT INTO t VALUES(5,9,3) ON CONFLICT(a) DO UPDATE SET b=7", "UNIQUE constraint failed: t.c")]
    [DataRow(ThreeKeys + "INSERT INTO t VALUES(1,9,9,7) ON CONFLICT(c) DO UPDATE SET b='c'", "UNIQUE constraint failed: t.d")]
    [DataRow("CREATE TABLE t(a UNIQUE, b NOT NULL); INSERT INTO t VALUES(1,2); INSERT INTO t VALUES(1,NULL) ON CONFLICT(a) DO UPDATE SET b='c'", "NOT NULL constraint failed: t.b", DisplayName = "lang_upsert: only uniqueness has clauses")]
    [DataRow("CREATE TABLE t(a UNIQUE, b CHECK(b<5)); INSERT INTO t VALUES(1,2); INSERT INTO t VALUES(1,9) ON CONFLICT(a) DO UPDATE SET b=1", "CHECK constraint failed: b<5")]
    public void Clauses_AnotherConstraintFails_IsItsError(string sql, string expected)
    {
        string error = ErrorOf(sql);

        Assert.AreEqual(expected, error);
    }

    /// <summary>Observed: a clause no constraint is left for, or for a rowid SQLite chooses, is not checked past its target.</summary>
    [TestMethod]
    [DataRow("CREATE TABLE t(a UNIQUE, b); INSERT INTO t VALUES(1,2) ON CONFLICT(a) DO UPDATE SET b=1 ON CONFLICT(a) DO UPDATE SET zz=nocol")]
    [DataRow("CREATE TABLE t(a UNIQUE, b); INSERT INTO t VALUES(1,2) ON CONFLICT(a) DO UPDATE SET b=1 ON CONFLICT DO UPDATE SET b=nocol")]
    [DataRow("CREATE TABLE t(a INTEGER PRIMARY KEY, b); INSERT INTO t(b) VALUES(2) ON CONFLICT(a) DO UPDATE SET b=nocol")]
    [DataRow("CREATE TABLE t(a INTEGER PRIMARY KEY, b); INSERT INTO t(b) VALUES(2) ON CONFLICT DO UPDATE SET b=nocol")]
    public void Clauses_ThatCannotAct_AreNotChecked(string sql)
    {
        string rows = Run(sql + "; SELECT b FROM t");

        Assert.AreEqual("2", rows);
    }

    [TestMethod]
    [DataRow("CREATE TABLE t(a INTEGER PRIMARY KEY, b); INSERT INTO t VALUES(1,1) ON CONFLICT DO UPDATE SET b=nocol", "no such column: nocol")]
    [DataRow("CREATE TABLE t(a, b); INSERT INTO t(rowid, b) VALUES(1,1) ON CONFLICT DO UPDATE SET b=nocol", "no such column: nocol")]
    [DataRow("CREATE TABLE t(a UNIQUE, b); INSERT INTO t VALUES(1,2) ON CONFLICT(a) DO UPDATE SET zz=nocol ON CONFLICT(z) DO NOTHING", "no such column: z", DisplayName = "Every target is checked before any SET")]
    [DataRow("INSERT INTO nope VALUES(1) ON CONFLICT DO UPDATE SET (a,b)=(1,2,3)", "2 columns assigned 3 values")]
    [DataRow("CREATE TABLE t(a UNIQUE, b); INSERT INTO t VALUES(1,2,3) ON CONFLICT(z) DO NOTHING", "table t has 2 columns but 3 values were supplied")]
    public void Clauses_BadName_IsAnErrorWithoutAConflict(string sql, string expected)
    {
        string error = ErrorOf(sql);

        Assert.AreEqual(expected, error);
    }
}
