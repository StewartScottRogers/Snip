using System.Collections;
using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Execution.Statements;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>
/// Rows found by key (<see cref="SqlKeyLookup"/>): the rows, order and errors of a scan, for only the rows that the key leaves. The
/// expected transcripts were observed from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlKeyLookupTests
{
    private const string Keyed = "CREATE TABLE s(id INTEGER PRIMARY KEY, u TEXT UNIQUE, q, x, y, UNIQUE(x, y));";

    [TestMethod]
    [DataRow("CREATE TABLE t(a INTEGER PRIMARY KEY, b); INSERT INTO t VALUES(3,'c'),(1,'a'),(2,'b'); SELECT * FROM t WHERE a = 2; SELECT * FROM t WHERE 2 = a; SELECT * FROM t WHERE a = '2'; SELECT * FROM t WHERE a = ' 2 '; SELECT * FROM t WHERE a = 2.0; SELECT * FROM t WHERE a = 2.5; SELECT * FROM t WHERE a = '2x'; SELECT * FROM t WHERE a = x'32'; SELECT * FROM t WHERE a = NULL; SELECT * FROM t WHERE rowid = 3; SELECT * FROM t WHERE oid = '1'; SELECT * FROM t WHERE a = 9;", "2,'b'\n2,'b'\n2,'b'\n2,'b'\n2,'b'\n3,'c'\n1,'a'")]
    [DataRow("CREATE TABLE t(a INTEGER PRIMARY KEY, b); INSERT INTO t VALUES(1,1),(2,2),(3,3); UPDATE t SET b = b * 10 WHERE a = '2' RETURNING *; UPDATE t SET a = a + 10 WHERE a = 3.0 RETURNING *; DELETE FROM t WHERE rowid = 1 RETURNING *; DELETE FROM t WHERE a = NULL RETURNING *; DELETE FROM t WHERE a = 'x' RETURNING *; SELECT * FROM t;", "2,20\n13,3\n1,1\n2,20\n13,3")]
    [DataRow("CREATE TABLE t(a TEXT UNIQUE, b); INSERT INTO t VALUES('1',1),('1.0',2),('a',3),(NULL,4),(NULL,5),(x'61',6); SELECT b FROM t WHERE a = 1; SELECT b FROM t WHERE a = 1.0; SELECT b FROM t WHERE a = 'A'; SELECT b FROM t WHERE a = x'61'; SELECT b FROM t WHERE a = NULL; SELECT b FROM t WHERE a IS NULL; SELECT b FROM t WHERE a IS 'a'; SELECT b FROM t WHERE a = CAST('1' AS INTEGER) ORDER BY b; SELECT b FROM t WHERE a = 'A' COLLATE NOCASE; SELECT b FROM t WHERE a COLLATE NOCASE = 'A';", "1\n2\n6\n4\n5\n3\n1\n2\n3\n3")]
    [DataRow("CREATE TABLE t(a UNIQUE, b); INSERT INTO t VALUES(1,1),('1',2),(1.5,3),('1.5',4),('a',5),(x'31',6); SELECT b FROM t WHERE a = 1; SELECT b FROM t WHERE a = '1'; SELECT b FROM t WHERE a = 1.0; SELECT b FROM t WHERE a = CAST(1 AS TEXT); SELECT b FROM t WHERE a = CAST('1' AS INTEGER) ORDER BY b; UPDATE t SET b = b + 10 WHERE a = '1.5' RETURNING b; UPDATE t SET b = b + 10 WHERE a = CAST('1.5' AS REAL) RETURNING b; DELETE FROM t WHERE a = x'31' RETURNING b;", "1\n2\n1\n2\n1\n2\n14\n13\n24\n6")]
    [DataRow("CREATE TABLE t(a REAL UNIQUE, b); INSERT INTO t VALUES(1,1),(2.5,2),('x',3); SELECT b FROM t WHERE a = 1; SELECT b FROM t WHERE a = '2.5'; SELECT b FROM t WHERE a = '1'; SELECT b FROM t WHERE a = 'x'; SELECT b FROM t WHERE a = ' 1.0';", "1\n2\n1\n3\n1")]
    [DataRow("CREATE TABLE t(a TEXT COLLATE NOCASE UNIQUE, b); INSERT INTO t VALUES('One',1),('two',2); SELECT b FROM t WHERE a = 'ONE'; SELECT b FROM t WHERE 'TWO' = a; UPDATE t SET b = 9 WHERE a = 'one' RETURNING a; DELETE FROM t WHERE a = 'TWO' RETURNING a; SELECT b FROM t WHERE a = 'ONE' COLLATE BINARY;", "1\n2\n'One'\n'two'")]
    [DataRow("CREATE TABLE t(a TEXT, b); INSERT INTO t VALUES('x',1),('X',2),('x ',3); CREATE UNIQUE INDEX i ON t(a); CREATE TABLE n(v TEXT COLLATE NOCASE); INSERT INTO n VALUES('X'); SELECT (SELECT group_concat(b) FROM t WHERE a = v) FROM n; SELECT (SELECT group_concat(b) FROM t WHERE v = a) FROM n; SELECT (SELECT group_concat(b) FROM t WHERE v = +a) FROM n;", "'2'\n'1,2'\n'1,2'")]
    [DataRow("CREATE TABLE t(a COLLATE RTRIM UNIQUE, b); INSERT INTO t VALUES('x',1),('y  ',2); SELECT b FROM t WHERE a = 'x   '; SELECT b FROM t WHERE a = 'y';", "1\n2")]
    [DataRow("CREATE TABLE t(a, b, c, UNIQUE(a, b)); INSERT INTO t VALUES(1,1,1),(1,2,2),(2,1,3),(NULL,1,4),(NULL,1,5); SELECT c FROM t WHERE a = 1 AND b = 2; SELECT c FROM t WHERE b = 1 AND c > 0 AND a = 2; SELECT c FROM t WHERE a = 1; SELECT c FROM t WHERE a = NULL AND b = 1; SELECT c FROM t WHERE a = 1 AND a = 2 AND b = 1; SELECT c FROM t WHERE a = 1 AND b = 2 OR c = 4;", "2\n3\n1\n2\n2\n4")]
    [DataRow("CREATE TABLE t(a TEXT, b, PRIMARY KEY(b DESC, a)) WITHOUT ROWID; INSERT INTO t VALUES('x',1),('y',2),('X',2); SELECT * FROM t WHERE b = 2 AND a = 'y'; SELECT * FROM t WHERE b = '2' AND a = 'y'; UPDATE t SET a = 'z' WHERE a = 'X' AND b = 2.0 RETURNING *; DELETE FROM t WHERE a = 'x' AND b = 1 RETURNING *; SELECT * FROM t;", "'y',2\n'z',2\n'x',1\n'y',2\n'z',2")]
    [DataRow("CREATE TABLE t(a, b, c AS (b * 2) UNIQUE); INSERT INTO t(a, b) VALUES(1,1),(2,2); CREATE UNIQUE INDEX p ON t(a) WHERE b > 1; CREATE UNIQUE INDEX e ON t(a + 1); SELECT * FROM t WHERE c = 4; SELECT * FROM t WHERE a = 1; SELECT * FROM t WHERE a + 1 = 3;", "2,2,4\n1,1,2\n2,2,4")]
    [DataRow("CREATE TABLE t(a INTEGER PRIMARY KEY, b); INSERT INTO t VALUES(1,1); SELECT * FROM t WHERE a = 1 AND zz = 1;", "error: no such column: zz")]
    [DataRow("CREATE TABLE t(a INTEGER PRIMARY KEY, b); INSERT INTO t VALUES(1,1),(2,2); SELECT * FROM t WHERE a = (SELECT 2); SELECT a AS b, b AS k FROM t WHERE k = 2 AND a = k; SELECT a + 1 AS k FROM t WHERE k = 2; SELECT t.a FROM t AS u, t WHERE u.a = 1; SELECT * FROM t WHERE a = \"a\"; SELECT * FROM t WHERE a = TRUE;", "2,2\n2,2\n2\n1\n2\n1,1\n2,2\n1,1")]
    [DataRow("CREATE TABLE s(id INTEGER PRIMARY KEY, q); CREATE TABLE t(a); INSERT INTO s VALUES(1,0),(2,0),(3,0); CREATE TRIGGER r AFTER INSERT ON t BEGIN UPDATE s SET q = q + 1 WHERE id = new.a; UPDATE s SET q = (SELECT q FROM s WHERE id = 3) + 10 WHERE new.a = id AND id = 2; DELETE FROM s WHERE id = new.a - 10; END; INSERT INTO t VALUES(1),(2),('2'),(3.0),(NULL),('x'),(11),(2); SELECT * FROM s;", "2,11\n3,1")]
    public void Where_NamingAKey_GivesTheShellsRows(string sql, string expected) =>
        Assert.AreEqual(expected, StatementScripts.Run(StatementScripts.NewDatabaseWithEveryStage(), sql));

    [TestMethod]
    [DataRow("SELECT a FROM t WHERE a = 2 AND abs(b) = 2;", "2")]
    [DataRow("SELECT a FROM t WHERE a = 1 AND abs(b) = 2;", "error: integer overflow")]
    [DataRow("SELECT a FROM t WHERE abs(b) = 2 AND +a = 2;", "error: integer overflow")]
    [DataRow("DELETE FROM t WHERE a = 7 AND abs(b) = 2; SELECT count(*) FROM t;", "2")]
    [DataRow("UPDATE t SET b = 3 WHERE a = 1 AND abs(b) = 2;", "error: integer overflow")]
    public void Where_ThatFailsForARow_FailsWhenItComesToThatRow(string sql, string expected) =>
        Assert.AreEqual(expected, StatementScripts.Run(StatementScripts.NewDatabaseWithEveryStage(), "CREATE TABLE t(a INTEGER PRIMARY KEY, b); INSERT INTO t VALUES(1,-9223372036854775808),(2,2); " + sql));

    // A row read from a database file has null for a VIRTUAL column until it is read.
    [TestMethod]
    public void Where_WithAValueThatFails_FailsAsAScanDoes()
    {
        SqlStatementExecutor database = StatementScripts.NewDatabase();
        StatementScripts.Run(database, "CREATE TABLE o(x, v AS (abs(x))); CREATE TABLE t(a INTEGER PRIMARY KEY); INSERT INTO t VALUES(1);");
        database.Catalogue.FindTable(new SqlQualifiedName(null, "o"))!.Put(1, [SqlValue.FromInteger(long.MinValue), null!]);

        Assert.AreEqual("error: integer overflow", StatementScripts.Run(database, "SELECT (SELECT a FROM t WHERE a = v) FROM o;"));
    }

    // Python's SQLite reads a double-quoted name that no column has as text (SqlColumnResolver).
    [TestMethod]
    public void Where_OfADoubleQuotedNameThatNoColumnHas_FindsTheText() =>
        Assert.AreEqual("'x',2", StatementScripts.Run("CREATE TABLE t(a UNIQUE, b); INSERT INTO t VALUES('x', 1), ('y', 1); UPDATE t SET b = 2 WHERE a = \"x\" RETURNING *;"));

    // SQLite's own search by rowid finds no row for this REAL, but its scan does (WHERE +rowid = ...).
    [TestMethod]
    public void Where_OfTheSmallestRowIdAsAReal_FindsTheRowAScanFinds() =>
        Assert.AreEqual("'least'", StatementScripts.Run("CREATE TABLE t(b); INSERT INTO t(rowid, b) VALUES(-9223372036854775808, 'least'), (1, 'one'); SELECT b FROM t WHERE rowid = -9223372036854775808.0;"));

    [TestMethod]
    [DataRow("SELECT * FROM s WHERE id = 3 + :zero * 0;")]
    [DataRow("SELECT (SELECT q FROM s WHERE id = o.id + :zero * 0) FROM (SELECT 3 AS id) o;")]
    [DataRow("UPDATE s SET q = 5 WHERE id = 3 + :zero * 0;")]
    [DataRow("DELETE FROM s WHERE rowid = 3 + :zero * 0;")]
    [DataRow("DELETE FROM s WHERE u = '3' AND :one;")]
    [DataRow("UPDATE s SET q = 5 WHERE :one AND x = 1 AND y = 3;")]
    [DataRow("SELECT * FROM s WHERE :one AND u = NULL;")]
    [DataRow("SELECT * FROM s WHERE :one AND id = 3 AND abs(q) = 0;")]
    public void Where_NamingAKey_IsNotEvaluatedForMoreRowsOfALargerTable(string sql) =>
        Assert.AreEqual(ReadsOver(8, sql), ReadsOver(64, sql));

    [TestMethod]
    [DataRow("SELECT * FROM s WHERE :one AND id = abs(3);")]
    [DataRow("SELECT * FROM s WHERE :one AND id = (SELECT 3);")]
    [DataRow("SELECT * FROM s WHERE :one AND id = 3 COLLATE NOCASE;")]
    [DataRow("SELECT * FROM s WHERE :one AND id = 0x3;")]
    [DataRow("SELECT * FROM s WHERE :one AND id = '3' || '';")]
    [DataRow("SELECT * FROM s WHERE :one AND id IS 3;")]
    [DataRow("SELECT * FROM s WHERE :one AND id = q;")]
    [DataRow("SELECT * FROM s WHERE :one AND x = 1;")]
    [DataRow("SELECT * FROM s WHERE :one AND u = CAST('3' AS INTEGER);")]
    [DataRow("SELECT * FROM s WHERE :one AND u = '3' AND abs(q) = 0;")]
    [DataRow("SELECT * FROM s WHERE :one AND u = NULL AND abs(q) = 0;")]
    [DataRow("SELECT * FROM s WHERE :one AND (id = 3 OR id = 4);")]
    [DataRow("SELECT q AS k FROM s WHERE :one AND k = 0 AND id = 3;")]
    public void Where_ThatAKeyMayNotDecide_IsEvaluatedForEveryRow(string sql) =>
        Assert.IsGreaterThanOrEqualTo(64, ReadsOver(64, sql));

    [TestMethod]
    public void Where_InATriggerNamingTheRowIdAsNew_IsNotEvaluatedForMoreRowsOfALargerTable()
    {
        int small = ReadsOfTriggerOver(8);

        Assert.IsGreaterThan(0, small);
        Assert.AreEqual(small, ReadsOfTriggerOver(256));
    }

    // Only a damaged database file can hold two rows of one key: the table is given them without a check.
    [TestMethod]
    [DataRow("CREATE TABLE t(a UNIQUE, b);", "5,1\n5,2\n5,3")]
    [DataRow("CREATE TABLE t(a PRIMARY KEY, b) WITHOUT ROWID;", "5,1\n5,2\n5,3")]
    [DataRow("CREATE TABLE t(a, b, UNIQUE(a), PRIMARY KEY(b DESC)) WITHOUT ROWID;", "5,3\n5,2\n5,1")]
    public void Where_NamingAKeyThatSeveralRowsHave_FindsThemAllInScanOrder(string create, string expected)
    {
        SqlStatementExecutor database = StatementScripts.NewDatabase();
        StatementScripts.Run(database, create);
        SqlTable table = database.Catalogue.FindTable(new SqlQualifiedName(null, "t"))!;
        foreach (int number in new[] { 1, 2, 3 })
        {
            table.Put(number, [SqlValue.FromInteger(5), SqlValue.FromInteger(number)]);
        }

        table.Put(4, [SqlValue.FromInteger(6), SqlValue.FromInteger(4)]);

        Assert.AreEqual(expected, StatementScripts.Run(database, "SELECT * FROM t WHERE a = 5;"));
        Assert.AreEqual("6,4", StatementScripts.Run(database, "DELETE FROM t WHERE a = 5; SELECT * FROM t;"));
    }

    [TestMethod]
    public void LazyRows_ReadInAnyWay_AreListedOnce()
    {
        int listed = 0;
        SqlLazyRows rows = new(() =>
        {
            listed++;
            return [[SqlValue.FromInteger(1)], [SqlValue.FromInteger(2)]];
        });

        Assert.AreEqual(0, listed);
        Assert.AreEqual(2, rows.Count);
        Assert.AreEqual(2, rows[1][0].Integer);
        IEnumerator each = ((IEnumerable)rows).GetEnumerator();
        Assert.IsTrue(each.MoveNext());
        Assert.AreEqual(1, listed);
    }

    private static int ReadsOver(int rows, string sql)
    {
        CountingParameters parameters = new();
        SqlStatementExecutor database = StatementScripts.NewDatabaseWithEveryStage(parameters);
        StatementScripts.Run(database, Keyed + Rows(rows));

        string transcript = StatementScripts.Run(database, sql);

        Assert.DoesNotContain("error", transcript);
        return parameters.Reads;
    }

    // UPDATE s SET q = q + 1 WHERE id = new.a, fired for 20 rows. SQL allows no parameter in a trigger, so the one that counts is put
    // into the trigger's statement here.
    private static int ReadsOfTriggerOver(int rows)
    {
        CountingParameters parameters = new();
        SqlStatementExecutor database = StatementScripts.NewDatabaseWithEveryStage(parameters);
        StatementScripts.Run(database, Keyed + Rows(rows) + "CREATE TABLE t(a);");
        SqlTable t = database.Catalogue.FindTable(new SqlQualifiedName(null, "t"))!;
        SqlTrigger trigger = new("main", "r", t, "t", "CREATE TRIGGER r AFTER INSERT ON t BEGIN SELECT 1; END");
        SqlCreateTriggerStatement definition = trigger.Definition! with { Body = StatementScripts.Parse("UPDATE s SET q = q + 1 WHERE :one AND id = new.a;") };
        SqlTriggerProgram program = new(new SqlStatementContext(database.Catalogue, database.Select, new SqlStatementOutcome()), trigger, definition);

        for (int fired = 0; fired < 20; fired++)
        {
            program.Run(t, null, new SqlTableRow(fired + 1, [SqlValue.FromInteger((fired % 4) + 1)]));
        }

        Assert.AreEqual("1,5\n2,5\n3,5\n4,5\n5,0", StatementScripts.Run(database, "SELECT id, q FROM s WHERE id < 6;"));
        return parameters.Reads;
    }

    private static string Rows(int count) =>
        $"INSERT INTO s VALUES {string.Join(", ", Enumerable.Range(1, count).Select(number => $"({number}, '{number}', 0, 1, {number})"))};";
}
