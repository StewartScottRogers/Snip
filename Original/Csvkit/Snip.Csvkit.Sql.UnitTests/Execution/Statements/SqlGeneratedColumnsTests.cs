using System.Globalization;
using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Execution.Statements;
using Snip.Csvkit.Sql.Storage;
using static Snip.Csvkit.Sql.UnitTests.Execution.Statements.StatementScripts;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>
/// Generated columns, VIRTUAL and STORED, in every statement: sqlite.org <c>gencol.html</c>, SQLite 3.50.4 documentation.
/// Every transcript was observed from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlGeneratedColumnsTests
{
    private const string Both =
        "CREATE TABLE t(id INTEGER PRIMARY KEY, a, b INT GENERATED ALWAYS AS (a*2) VIRTUAL, c TEXT AS (a||'-'||b) STORED, d AS (id+100), n DEFAULT 'dn');";

    [TestMethod]
    [DataRow("INSERT INTO t VALUES(1,5,'x') RETURNING *", "1,5,10,'5-10',101,'x'", DisplayName = "Without a column list")]
    [DataRow("INSERT INTO t(a) VALUES(5); SELECT * FROM t", "1,5,10,'5-10',101,'dn'")]
    [DataRow("INSERT INTO t(a) SELECT 7 RETURNING typeof(b), typeof(c), typeof(d)", "'integer','text','integer'")]
    [DataRow("INSERT INTO t(a) VALUES(NULL) RETURNING *", "1,NULL,NULL,NULL,101,'dn'")]
    [DataRow("INSERT INTO t DEFAULT VALUES; SELECT * FROM t", "1,NULL,NULL,NULL,101,'dn'")]
    [DataRow("INSERT INTO t VALUES(1,2,3,4,5,6)", "error: table t has 3 columns but 6 values were supplied")]
    [DataRow("INSERT INTO t(a,b) VALUES(1,2)", "error: cannot INSERT into generated column \"b\"")]
    [DataRow("INSERT INTO t(zz,b) VALUES(1,2)", "error: table t has no column named zz")]
    [DataRow("INSERT INTO t(C,zz) VALUES(1,2)", "error: cannot INSERT into generated column \"c\"")]
    [DataRow("INSERT INTO t VALUES(1,5,'x'); UPDATE t SET (a,n)=(6,b) RETURNING *", "1,6,12,'6-12',101,10")]
    [DataRow("INSERT INTO t VALUES(1,5,'x'); UPDATE t SET id=id+50 WHERE b=10 RETURNING *", "51,5,10,'5-10',151,'x'")]
    [DataRow("UPDATE t SET b=1", "error: cannot UPDATE generated column \"b\"")]
    [DataRow("UPDATE t SET (a,c)=(1,2)", "error: cannot UPDATE generated column \"c\"")]
    [DataRow("UPDATE t SET b=zz", "error: no such column: zz")]
    [DataRow("INSERT INTO t VALUES(1,5,'x'); CREATE TABLE s(x); INSERT INTO s VALUES(40); UPDATE t SET a=s.x+t.b, n=t.c FROM s WHERE t.d=101 RETURNING *", "1,50,100,'50-100',101,'5-10'")]
    [DataRow("INSERT INTO t VALUES(1,5,'x'); INSERT INTO t VALUES(1,8,'y') ON CONFLICT(id) DO UPDATE SET a=excluded.a+excluded.b, n=excluded.c RETURNING *", "1,24,48,'24-48',101,'8-16'")]
    [DataRow("INSERT INTO t VALUES(1,5,'x') ON CONFLICT(id) DO UPDATE SET b=3", "error: cannot UPDATE generated column \"b\"")]
    [DataRow("INSERT INTO t VALUES(1,5,'x'); DELETE FROM t WHERE c LIKE '5%' RETURNING b, c", "10,'5-10'")]
    [DataRow("INSERT INTO t VALUES(1,5,'x'); CREATE TABLE u AS SELECT b, c FROM t; SELECT * FROM u", "10,'5-10'")]
    public void Run_StatementOfATableWithBothKinds_ReadsAndWritesThem(string sql, string expected)
    {
        string transcript = Run(Both + sql);

        Assert.AreEqual(expected, transcript);
    }

    [TestMethod]
    [DataRow("SELECT x, b FROM s LEFT JOIN t ON d=x", "101,10\n7,NULL")]
    [DataRow("SELECT p.b, q.b FROM t p JOIN t q USING(d)", "10,10")]
    [DataRow("SELECT count(b), min(c) FROM t WHERE 0", "0,NULL")]
    [DataRow("SELECT q FROM (SELECT b AS q FROM t) WHERE q>1", "10")]
    [DataRow("WITH w AS (SELECT * FROM t) SELECT d, c FROM w", "101,'5-10'")]
    [DataRow("SELECT b FROM t WHERE b IN (SELECT b FROM t)", "10")]
    [DataRow("SELECT b, count(*) FROM t GROUP BY b HAVING max(d)=101 ORDER BY b", "10,1")]
    public void Run_SelectOverVirtualColumns_ComputesThem(string sql, string expected)
    {
        string transcript = Run(NewDatabaseWithEveryStage(), Both + "CREATE TABLE s(x); INSERT INTO s VALUES(101),(7); INSERT INTO t(a) VALUES(5);" + sql);

        Assert.AreEqual(expected, transcript);
    }

    [TestMethod]
    [DataRow("x, y AS (x) NOT NULL", "INSERT INTO t VALUES(NULL)", "error: NOT NULL constraint failed: t.y")]
    [DataRow("x, y AS (x) NOT NULL", "INSERT OR IGNORE INTO t VALUES(NULL),(1); SELECT * FROM t", "1,1")]
    [DataRow("x, y AS (x) NOT NULL", "INSERT OR REPLACE INTO t VALUES(NULL)", "error: NOT NULL constraint failed: t.y")]
    [DataRow("x, y AS (x) NOT NULL ON CONFLICT REPLACE", "INSERT INTO t VALUES(NULL)", "error: NOT NULL constraint failed: t.y")]
    [DataRow("p NOT NULL ON CONFLICT REPLACE DEFAULT 3, y AS (p+1) STORED NOT NULL, z NOT NULL", "INSERT INTO t VALUES(NULL,1); SELECT * FROM t", "3,4,1", DisplayName = "A DEFAULT put in place of NULL is computed with")]
    [DataRow("y AS (z) NOT NULL, z NOT NULL", "INSERT INTO t VALUES(NULL)", "error: NOT NULL constraint failed: t.z", DisplayName = "Ordinary columns first")]
    [DataRow("x, y AS (abs(x)) CHECK(y<10)", "INSERT INTO t VALUES(-10)", "error: CHECK constraint failed: y<10")]
    [DataRow("x, y AS (abs(x)) CHECK(y<10)", "INSERT INTO t VALUES(-9); UPDATE t SET x=x-1", "error: CHECK constraint failed: y<10")]
    [DataRow("x, y AS (lower(x)) UNIQUE", "INSERT INTO t VALUES('A'),('a')", "error: UNIQUE constraint failed: t.y")]
    [DataRow("x, y AS (lower(x)) UNIQUE ON CONFLICT REPLACE", "INSERT INTO t VALUES('A'),('a'); SELECT * FROM t", "'a','a'")]
    [DataRow("x, y AS (lower(x)) STORED", "CREATE UNIQUE INDEX i ON t(y); INSERT INTO t VALUES('A'),('a')", "error: UNIQUE constraint failed: t.y")]
    [DataRow("x, y AS (abs(x))", "INSERT OR IGNORE INTO t VALUES(-9223372036854775807-1)", "error: integer overflow", DisplayName = "A VIRTUAL column that fails keeps the row out, under any OR")]
    [DataRow("x TEXT COLLATE NOCASE, y AS (x), z COLLATE NOCASE AS (x)", "INSERT INTO t VALUES('Ab'); SELECT x='ab', y='ab', z='ab' FROM t", "1,0,1", DisplayName = "A column has its own collation only")]
    [DataRow("x, i INT AS (x), r REAL AS (x), t TEXT AS (x) STORED, n AS (x) STORED", "INSERT INTO t VALUES('7'); SELECT * FROM t", "'7',7,7.0,'7','7'", DisplayName = "The column's affinity")]
    public void Run_ConstraintOnAGeneratedColumn_HoldsItsValue(string columns, string sql, string expected)
    {
        string transcript = Run($"CREATE TABLE t({columns}); {sql}");

        Assert.AreEqual(expected, transcript);
    }

    /// <summary>A circle through a STORED column makes a table that can be read and takes no row, even an UPDATE of none.</summary>
    [TestMethod]
    [DataRow("a, b AS (c) STORED, c AS (b) STORED", "c")]
    [DataRow("a, b AS (c) STORED, c AS (b), d AS (b), e AS (a)", "d")]
    [DataRow("a, b AS (b) STORED", "b")]
    public void Run_CircleThroughAStoredColumn_RefusesEveryWrite(string columns, string named)
    {
        string transcript = Run($"CREATE TABLE t({columns}); SELECT * FROM t; INSERT INTO t VALUES(1); UPDATE t SET a=1 WHERE 0; DELETE FROM t; SELECT 'end'");

        string loop = $"error: generated column loop on \"{named}\"";
        Assert.AreEqual($"{loop}\n{loop}\n'end'", transcript);
    }

    [TestMethod]
    [DataRow("a ANY, b INT AS (a), c TEXT AS (a) STORED", "INSERT INTO t VALUES('5') RETURNING b, typeof(b), c", "5,'integer','5'")]
    [DataRow("a ANY, b INT AS (a)", "INSERT INTO t VALUES('x') RETURNING b", "'x'", DisplayName = "SQLite does not hold a VIRTUAL column to its type")]
    [DataRow("a ANY, b INT AS (a) STORED, CHECK(1)", "INSERT INTO t VALUES('x')", "error: cannot store TEXT value in INT column t.b")]
    [DataRow("a ANY, b INT AS (a) STORED", "INSERT INTO t VALUES('x')", "error: cannot store TEXT value in INT column t.b", DisplayName = "Not as SQLite, which writes what its integrity_check then faults (ADR-0357)")]
    [DataRow("c INT AS (a) STORED, a ANY, d INT, CHECK(1)", "INSERT INTO t VALUES('x', 'y')", "error: cannot store TEXT value in INT column t.d", DisplayName = "Ordinary columns first")]
    [DataRow("a INT, n ANY NOT NULL, c ANY AS (abs(a)) STORED", "INSERT OR IGNORE INTO t VALUES('x', NULL)", "error: cannot store TEXT value in INT column t.a", DisplayName = "And before NOT NULL and the expressions")]
    [DataRow("id INTEGER PRIMARY KEY, a INT, c ANY AS (1)", "INSERT INTO t VALUES(1, 1); INSERT INTO t VALUES(1, 'x') ON CONFLICT(id) DO NOTHING", "error: cannot store TEXT value in INT column t.a")]
    [DataRow("id INTEGER PRIMARY KEY, n ANY, c INT AS (n) STORED CHECK(c <> 'q')", "INSERT INTO t VALUES(1, 1); INSERT OR IGNORE INTO t VALUES(1, 'x')", "error: cannot store TEXT value in INT column t.c")]
    public void Run_StrictTable_HoldsStoredColumnsToTheirTypes(string columns, string sql, string expected)
    {
        string transcript = Run($"CREATE TABLE t({columns}) STRICT; {sql}");

        Assert.AreEqual(expected, transcript);
    }

    [TestMethod]
    [DataRow("date(a)", "'2024-02-28'", "'2024-02-28'")]
    [DataRow("date(a)", "'rubbish'", "NULL")]
    [DataRow("date(a)", "NULL", "NULL")]
    [DataRow("date(a)", "'NOW'", "error: non-deterministic use of date() in a generated column")]
    [DataRow("DateTime(a)", "'subsec'", "error: non-deterministic use of datetime() in a generated column")]
    [DataRow("datetime()", "1", "error: non-deterministic use of datetime() in a generated column")]
    [DataRow("date('now', a)", "NULL", "error: non-deterministic use of date() in a generated column")]
    [DataRow("date('now', a)", "'bad'", "error: non-deterministic use of date() in a generated column")]
    [DataRow("date('2024-01-01', a)", "'localtime'", "error: non-deterministic use of date() in a generated column")]
    [DataRow("date('2024-01-01', a)", "'UTC'", "error: non-deterministic use of date() in a generated column")]
    [DataRow("date('2024-01-01', a)", "'+1 day'", "'2024-01-02'")]
    [DataRow("date(a, 'utc')", "'bad'", "NULL", DisplayName = "No time to take to UTC")]
    [DataRow("strftime('%Y', a)", "'2024-02-28'", "'2024'")]
    [DataRow("strftime(a)", "'%Y'", "error: non-deterministic use of strftime() in a generated column")]
    [DataRow("strftime(a, 'now')", "NULL", "NULL")]
    [DataRow("strftime()", "1", "NULL")]
    [DataRow("timediff(a, 'now')", "NULL", "NULL")]
    [DataRow("timediff(a, 'now')", "'zz'", "NULL")]
    [DataRow("timediff(a, 'now')", "'2024-01-01'", "error: non-deterministic use of timediff() in a generated column")]
    [DataRow("timediff(a, NULL)", "'now'", "error: non-deterministic use of timediff() in a generated column")]
    [DataRow("timediff(a, '2023-01-01')", "'2024-01-01'", "'+0001-00-00 00:00:00.000'")]
    public void Run_DateFunction_MayNotReadTheClock(string expression, string value, string expected)
    {
        string transcript = Run($"CREATE TABLE t(a, b AS ({expression})); INSERT INTO t VALUES({value}) RETURNING b");

        Assert.AreEqual(expected, transcript);
    }

    /// <summary>A row read from a file has null where its VIRTUAL columns go until a statement reads them.</summary>
    [TestMethod]
    [DataRow("SELECT a FROM t", "5\n-9223372036854775808")]
    [DataRow("SELECT d, c FROM t WHERE k=1", "7,6")]
    [DataRow("SELECT c FROM t", "error: integer overflow")]
    [DataRow("SELECT count(*) FROM t", "2")]
    [DataRow("UPDATE t SET k=3 WHERE k=1 RETURNING *", "5,6,7,3")]
    [DataRow("UPDATE t SET k=3 WHERE k=2", "error: integer overflow")]
    [DataRow("CREATE INDEX i ON t(d)", "error: integer overflow")]
    [DataRow("DELETE FROM t WHERE k=2; CREATE INDEX i ON t(d); SELECT * FROM t", "5,6,7,1")]
    [DataRow("SELECT x.d, y.d FROM t x JOIN t y ON x.k=y.k AND y.k=1", "7,7")]
    public void Run_RowsReadFromAFile_AreComputedOnlyWhenRead(string sql, string expected)
    {
        SqlStatementExecutor database = NewDatabaseWithEveryStage();
        Run(database, "CREATE TABLE t(a, c AS (abs(a)+1), d AS (c+1), k)");
        SqlTable table = database.Catalogue.FindTable(new SqlQualifiedName(null, "t"))!;
        table.Put(1, [SqlValue.FromInteger(5), null!, null!, SqlValue.FromInteger(1)]);
        table.Put(2, [SqlValue.FromInteger(long.MinValue), null!, null!, SqlValue.FromInteger(2)]);

        string transcript = Run(database, sql);

        Assert.AreEqual(expected, transcript);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Run_LongestChainOfColumns_IsComputedEitherWayRound(bool eachReadsTheNext)
    {
        const int Last = 1999;
        string chain = string.Join(',', Enumerable.Range(1, Last).Select(column => eachReadsTheNext
            ? $"c{column} AS ({(column == Last ? "a" : $"c{column + 1}")}+1)"
            : $"c{column} AS ({(column == 1 ? "a" : $"c{column - 1}")}+1)"));
        string end = eachReadsTheNext ? "c1" : $"c{Last}";

        string transcript = Run($"CREATE TABLE t(a, {chain}); INSERT INTO t VALUES(1); SELECT {end} FROM t");

        Assert.AreEqual((Last + 1).ToString(CultureInfo.InvariantCulture), transcript);
    }

    /// <summary>Each column is computed once for a row, however many others read it: 60 that each read the last twice.</summary>
    [TestMethod]
    public void Read_ColumnsThatEachReadTheLastTwice_ComputesEachOnce()
    {
        string columns = string.Join(',', Enumerable.Range(1, 60).Select(column => $"c{column} AS (c{column - 1} + c{column - 1} - c{column - 1})"));
        SqlStatementExecutor database = NewDatabase();
        Run(database, $"CREATE TABLE t(c0, {columns})");
        SqlTable table = database.Catalogue.FindTable(new SqlQualifiedName(null, "t"))!;
        SqlValue[] row = new SqlValue[61];
        row[0] = SqlValue.FromInteger(3);

        SqlValue last = table.ValueIn(row, 60);

        Assert.AreEqual(3, last.Integer);
        Assert.IsTrue(Array.TrueForAll(row, value => value is not null));
    }

    [TestMethod]
    public void Run_TextDoubledPastTheLimit_IsSqliteError()
    {
        string columns = string.Join(',', Enumerable.Range(1, 21).Select(column => $"c{column} AS (c{column - 1} || c{column - 1})"));

        string transcript = Run($"CREATE TABLE t(c0, {columns}); INSERT INTO t VALUES(printf('%1000d', 1)); SELECT 'end'");

        Assert.AreEqual("error: string or blob too big\n'end'", transcript);
    }
}
