using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Execution.Statements;
using Snip.Csvkit.Sql.Session;
using Snip.Csvkit.Sql.Storage;
using static Snip.Csvkit.Sql.UnitTests.Session.SessionQueries;

namespace Snip.Csvkit.Sql.UnitTests.Session;

/// <summary>
/// Rows a database file already holds. "Observed" is the sqlite3 3.50.4 shell reading a file whose schema text was changed
/// through <c>PRAGMA writable_schema</c> after its rows were written.
/// </summary>
[TestClass]
public sealed class SqlStoredRowLoadTests
{
    private static readonly SqlQualifiedName T = new("main", "t");

    // Observed: every row is read back.
    [TestMethod]
    public void LoadStoredRows_RowsBreakingEveryConstraint_AreStoredAndLaterStatementsAreChecked()
    {
        SqlSession session = NewSession("CREATE TABLE t(a UNIQUE CHECK(a > 5), b NOT NULL)");

        int loaded = session.LoadStoredRows(T, [Row(1, Int(1), SqlValue.Null), Row(2, Int(1), Int(2))]);

        Assert.AreEqual(2, loaded);
        Assert.AreEqual("1,NULL;1,2", RowsOf(session, "SELECT * FROM t"));
        Assert.AreEqual("CHECK constraint failed: a > 5", ErrorOf(session, "INSERT INTO t VALUES (2, 2)"));
        Assert.AreEqual("NOT NULL constraint failed: t.b", ErrorOf(session, "INSERT INTO t VALUES (9, NULL)"));
        session.Execute("INSERT INTO t VALUES (9, 9)");
        Assert.AreEqual("UNIQUE constraint failed: t.a", ErrorOf(session, "INSERT INTO t VALUES (9, 9)"));
        Assert.AreEqual("CHECK constraint failed: a > 5", ErrorOf(session, "UPDATE t SET a = 2 WHERE a = 9"));
    }

    /// <summary>CREATE TABLE AS makes a table with no constraints, and copying the rows into one that has them checks each.</summary>
    [TestMethod]
    public void LoadStoredRows_RowsCopiedBySql_AreCheckedAgain()
    {
        SqlSession session = NewSession("CREATE TABLE t(a CHECK(a > 5))", "CREATE TABLE u(a CHECK(a > 5))");
        session.LoadStoredRows(T, [Row(1, Int(1))]);

        session.Execute("CREATE TABLE copy AS SELECT * FROM t");

        Assert.AreEqual("1", RowsOf(session, "SELECT * FROM copy"));
        Assert.AreEqual("CHECK constraint failed: a > 5", ErrorOf(session, "INSERT INTO u SELECT * FROM t"));
    }

    /// <summary>The rowid is kept, and is the INTEGER PRIMARY KEY's value whatever the record holds (fileformat2.html 2.3).</summary>
    [TestMethod]
    public void LoadStoredRows_RowIds_AreKept()
    {
        SqlSession session = NewSession("CREATE TABLE t(id INTEGER PRIMARY KEY, a)");

        session.LoadStoredRows(T, [Row(9, SqlValue.Null, Int(1)), Row(4, Int(70), Int(2))]);

        Assert.AreEqual("4,2;9,1", RowsOf(session, "SELECT * FROM t"));
    }

    [TestMethod]
    public void LoadStoredRows_ShortAndLongRows_TakeDefaultsAndDropTheRest()
    {
        SqlSession session = NewSession("CREATE TABLE t(a TEXT, b DEFAULT 'd', c)");

        session.LoadStoredRows(T, [Row(1), Row(2, Int(1), Int(2), Int(3), Int(4))]);

        Assert.AreEqual("null,NULL,d,NULL;text,1,2,3", RowsOf(session, "SELECT typeof(a), a, b, c FROM t"));
    }

    /// <summary>Observed for every row: only a constant is read from the schema, and nothing else is evaluated.</summary>
    [TestMethod]
    [DataRow("5", "integer,5")]
    [DataRow("-5", "integer,-5")]
    [DataRow("(+3)", "integer,3")]
    [DataRow("(- - 4)", "integer,4")]
    [DataRow("TRUE", "integer,1")]
    [DataRow("(TRUE)", "integer,1")]
    [DataRow("(-TRUE)", "integer,-1")]
    [DataRow("(NULL)", "null,NULL")]
    [DataRow("(- CAST('5' AS INTEGER))", "integer,-5")]
    [DataRow("(~5)", "null,NULL")]
    [DataRow("(NOT 1)", "null,NULL")]
    [DataRow("(1+2)", "null,NULL")]
    [DataRow("(- (1+2))", "null,NULL")]
    [DataRow("(CAST(abs(1) AS INTEGER))", "null,NULL")]
    [DataRow("(5 COLLATE NOCASE)", "null,NULL")]
    [DataRow("(random())", "null,NULL")]
    [DataRow("CURRENT_TIME", "null,NULL")]
    [DataRow("CURRENT_DATE", "null,NULL")]
    [DataRow("CURRENT_TIMESTAMP", "null,NULL")]
    public void LoadStoredRows_MissingValue_IsAConstantDefaultOrNull(string value, string expected)
    {
        SqlSession session = NewSession($"CREATE TABLE t(a, z DEFAULT {value})");

        session.LoadStoredRows(T, [Row(1, Int(1)), Row(2, Int(1))]);

        Assert.AreEqual($"{expected};{expected}", RowsOf(session, "SELECT typeof(z), z FROM t"));
    }

    /// <summary>autoinc.html: the next rowid is one more than the largest the table ever held.</summary>
    [TestMethod]
    public void LoadStoredRows_AutoincrementTable_NotesTheLargestRowId()
    {
        SqlSession session = NewSession("CREATE TABLE t(id INTEGER PRIMARY KEY AUTOINCREMENT)");

        session.LoadStoredRows(T, []);
        Assert.AreEqual(string.Empty, RowsOf(session, "SELECT * FROM sqlite_sequence"));
        session.LoadStoredRows(T, [Row(3), Row(8)]);

        Assert.AreEqual("t,8", RowsOf(session, "SELECT * FROM sqlite_sequence"));
    }

    /// <summary>
    /// Loaded rows hold later statements to their keys exactly as inserted ones do: each script runs on both. The results are
    /// SQLite's documentation's, not measured: <c>lang_conflict.html</c>, <c>lang_upsert.html</c>, <c>partialindex.html</c>.
    /// </summary>
    [TestMethod]
    [DataRow("t(abs(a))", "INSERT INTO t VALUES(1, 'n')", "UNIQUE constraint failed: index 'i'", "-1,x;2,y;NULL,z;NULL,w")]
    [DataRow("t(abs(a))", "INSERT INTO t VALUES(NULL, 'n')", null, "-1,x;2,y;NULL,z;NULL,w;NULL,n")]
    [DataRow("t(abs(a))", "INSERT OR REPLACE INTO t VALUES(1, 'n')", null, "2,y;NULL,z;NULL,w;1,n")]
    [DataRow("t(abs(a))", "INSERT OR IGNORE INTO t VALUES(1, 'n'), (3, 'm'), (-3, 'o')", null, "-1,x;2,y;NULL,z;NULL,w;3,m")]
    [DataRow("t(abs(a))", "INSERT INTO t VALUES(1, 'n') ON CONFLICT(abs(a)) DO UPDATE SET b = excluded.b", null, "-1,n;2,y;NULL,z;NULL,w")]
    [DataRow("t(abs(a))", "INSERT INTO t VALUES(1, 'n'), (3, 'm') ON CONFLICT DO NOTHING", null, "-1,x;2,y;NULL,z;NULL,w;3,m")]
    [DataRow("t(abs(a))", "UPDATE t SET a = 3 - abs(a)", "UNIQUE constraint failed: index 'i'", "-1,x;2,y;NULL,z;NULL,w")]
    [DataRow("t(abs(a))", "UPDATE OR REPLACE t SET a = 3 - abs(a)", null, "2,x;NULL,z;NULL,w")]
    [DataRow("t(abs(a))", "UPDATE t SET a = -a", null, "1,x;-2,y;NULL,z;NULL,w")]
    [DataRow("t(abs(a))", "DELETE FROM t WHERE a = -1; INSERT INTO t VALUES(1, 'n')", null, "2,y;NULL,z;NULL,w;1,n")]
    [DataRow("t(abs(a))", "DELETE FROM t WHERE a = -1; INSERT INTO t VALUES(2, 'n')", "UNIQUE constraint failed: index 'i'", "2,y;NULL,z;NULL,w")]
    [DataRow("t(b COLLATE NOCASE)", "INSERT INTO t VALUES(5, 'X')", "UNIQUE constraint failed: t.b", "-1,x;2,y;NULL,z;NULL,w")]
    [DataRow("t(b COLLATE RTRIM)", "INSERT INTO t VALUES(5, 'X'), (6, 'x  ')", "UNIQUE constraint failed: t.b", "-1,x;2,y;NULL,z;NULL,w")]
    [DataRow("t(a > 0) WHERE a > 0", "INSERT INTO t VALUES(-1, 'n')", null, "-1,x;2,y;NULL,z;NULL,w;-1,n")]
    [DataRow("t(a > 0) WHERE a > 0", "INSERT INTO t VALUES(9, 'n')", "UNIQUE constraint failed: index 'i'", "-1,x;2,y;NULL,z;NULL,w")]
    [DataRow("t(a > 0) WHERE a > 0", "UPDATE t SET a = 1 WHERE b = 'x'", "UNIQUE constraint failed: index 'i'", "-1,x;2,y;NULL,z;NULL,w")]
    public void LoadStoredRows_UniqueIndex_HoldsLaterStatementsAsInsertedRowsDo(string index, string script, string? error, string expected)
    {
        SqlValue[][] rows = [[Int(-1), SqlValue.FromText("x")], [Int(2), SqlValue.FromText("y")], [SqlValue.Null, SqlValue.FromText("z")], [SqlValue.Null, SqlValue.FromText("w")]];
        SqlSession loaded = NewSession("CREATE TABLE t(a, b)", $"CREATE UNIQUE INDEX i ON {index}");
        loaded.LoadStoredRows(T, rows.Select((row, position) => new SqlTableRow(position + 1, [.. row])));
        SqlSession inserted = NewSession("CREATE TABLE t(a, b)", $"CREATE UNIQUE INDEX i ON {index}");
        inserted.InsertRows(T, ["a", "b"], rows);

        foreach (SqlSession session in new[] { loaded, inserted })
        {
            Assert.AreEqual(error, FirstErrorOf(session, script));
            Assert.AreEqual(expected, RowsOf(session, "SELECT a, b FROM t"));
        }
    }

    /// <summary>Whether the keys are first computed before the transaction, in it or after it, a ROLLBACK brings each one back.</summary>
    [TestMethod]
    [DataRow("INSERT INTO t VALUES(9)", "DELETE FROM t WHERE a = -1")]
    [DataRow("SELECT 1", "DELETE FROM t WHERE a = -1; INSERT INTO t VALUES(1)")]
    [DataRow("SELECT 1", "DELETE FROM t WHERE a = -1")]
    [DataRow("SELECT 1", "DELETE FROM t")]
    [DataRow("SELECT 1", "UPDATE t SET a = a + 10")]
    [DataRow("SELECT 1", "INSERT OR REPLACE INTO t VALUES(1), (2)")]
    [DataRow("SELECT 1", "DROP INDEX i; DELETE FROM t; INSERT INTO t VALUES(1), (1)")]
    public void LoadStoredRows_ChangesRolledBack_EveryKeyIsTakenAgainAndNoOther(string before, string change)
    {
        SqlSession session = NewSession("CREATE TABLE t(a)", "CREATE UNIQUE INDEX i ON t(abs(a))");
        session.LoadStoredRows(T, [Row(1, Int(-1)), Row(2, Int(2))]);
        session.Execute(before);
        session.Commit();
        string rows = RowsOf(session, "SELECT a FROM t");
        session.Execute("BEGIN");
        Assert.IsNull(FirstErrorOf(session, change));

        session.Rollback();

        Assert.AreEqual(rows, RowsOf(session, "SELECT a FROM t"));
        Assert.AreEqual("UNIQUE constraint failed: index 'i'", ErrorOf(session, "INSERT INTO t VALUES(1)"));
        Assert.AreEqual("UNIQUE constraint failed: index 'i'", ErrorOf(session, "INSERT INTO t VALUES(-2)"));
        Assert.AreEqual(1, session.Execute("INSERT INTO t VALUES(11)").RowsAffected);
    }

    /// <summary>
    /// A row whose key cannot be computed might have the key of the row to write, so no statement that compares keys goes on,
    /// OR IGNORE and OR REPLACE included: neither resolves an error that is no constraint's (<c>lang_conflict.html</c>, not
    /// measured). A NULL key and a DELETE compare none.
    /// </summary>
    [TestMethod]
    [DataRow("t(abs(a))", "INSERT INTO t VALUES(3)")]
    [DataRow("t(abs(a))", "INSERT OR IGNORE INTO t VALUES(1)")]
    [DataRow("t(abs(a))", "INSERT OR REPLACE INTO t VALUES(1)")]
    [DataRow("t(abs(a))", "INSERT INTO t VALUES(1) ON CONFLICT DO NOTHING")]
    [DataRow("t(abs(a))", "UPDATE t SET a = 3 WHERE a = 2")]
    [DataRow("t(a) WHERE abs(a) > 0", "INSERT INTO t VALUES(3)")]
    public void LoadStoredRows_UniqueIndexThatFailsForOneRow_WritesNothingUntilTheRowIsGone(string index, string sql)
    {
        SqlSession session = NewSession("CREATE TABLE t(a)", $"CREATE UNIQUE INDEX i ON {index}");
        session.LoadStoredRows(T, [Row(1, Int(1)), Row(2, Int(long.MinValue)), Row(3, Int(2))]);

        Assert.AreEqual("integer overflow", ErrorOf(session, sql));
        Assert.AreEqual("integer overflow", ErrorOf(session, sql));
        Assert.AreEqual("1;-9223372036854775808;2", RowsOf(session, "SELECT a FROM t"));
        session.Execute("DELETE FROM t WHERE a < 0");

        Assert.AreEqual("UNIQUE constraint failed: ", ErrorOf(session, "INSERT INTO t VALUES(1)")[..26]);
        Assert.AreEqual("UNIQUE constraint failed: ", ErrorOf(session, "INSERT INTO t VALUES(2)")[..26]);
        Assert.AreEqual(1, session.Execute("INSERT INTO t VALUES(3)").RowsAffected);
    }

    [TestMethod]
    public void LoadStoredRows_UniqueIndexThatFailsForOneRow_LetsANullKeyIn()
    {
        SqlSession session = NewSession("CREATE TABLE t(a)", "CREATE UNIQUE INDEX i ON t(abs(a))");
        session.LoadStoredRows(T, [Row(1, Int(long.MinValue))]);

        session.Execute("INSERT INTO t VALUES(NULL)");

        Assert.AreEqual("-9223372036854775808;NULL", RowsOf(session, "SELECT a FROM t"));
    }

    /// <summary>
    /// A STRICT table's rows are held to its types as the file has them, before any affinity: <c>'5'</c> in an INT column is
    /// no 5. The message is that of <c>PRAGMA integrity_check</c> (observed), and the row is not stored.
    /// </summary>
    [TestMethod]
    public void LoadStoredRows_StrictTablesValueOfAnotherType_IsRefused()
    {
        SqlSession session = NewSession("CREATE TABLE t(a INT, r REAL, f ANY) STRICT");

        session.LoadStoredRows(T, [Row(1, Int(5), Int(5), SqlValue.FromText("5"))]);
        SqlException error = Assert.ThrowsExactly<SqlException>(() => session.LoadStoredRows(T, [Row(2, SqlValue.FromText("5"))]));

        Assert.AreEqual("non-INT value in t.a", error.Message);
        Assert.AreEqual("integer,5,real,5.0,text,5", RowsOf(session, "SELECT typeof(a), a, typeof(r), r, typeof(f), f FROM t"));
    }

    /// <summary>fileformat2.html 2.4: a WITHOUT ROWID table's record begins with the key's columns, in the key's order.</summary>
    [TestMethod]
    public void LoadStoredRows_WithoutRowIdTable_TakesTheKeysColumnsFirst()
    {
        SqlSession session = NewSession("CREATE TABLE t(a, v AS (a), b TEXT, c DEFAULT 'd', PRIMARY KEY(b DESC, a)) WITHOUT ROWID");

        int loaded = session.LoadStoredRows(T, [Row(1, Int(1), Int(2)), Row(2, Int(3), Int(4), Int(5), Int(6))]);

        Assert.AreEqual(2, loaded);
        Assert.AreEqual("4,4,3,5;2,2,1,d", RowsOf(session, "SELECT * FROM t"));
        Assert.AreEqual("UNIQUE constraint failed: t.b, t.a", ErrorOf(session, "INSERT INTO t(a, b) VALUES (4, 3)"));
    }

    /// <summary>The first message is that of <c>PRAGMA integrity_check</c> (observed).</summary>
    [TestMethod]
    [DataRow("a INTEGER, b, PRIMARY KEY(b, a)", 1L, null, "NULL value in t.a")]
    [DataRow("a, b, PRIMARY KEY(a COLLATE NOCASE, a)", 1L, 2L, "a record has two values for one column")]
    [DataRow("a, b, c, PRIMARY KEY(c, b, a)", 1L, 2L, "a record is too short for its PRIMARY KEY")]
    public void LoadStoredRows_RecordThatHasNoKey_IsRefused(string columns, long first, object? second, string expected)
    {
        SqlSession session = NewSession($"CREATE TABLE t({columns}) WITHOUT ROWID");

        SqlException error = Assert.ThrowsExactly<SqlException>(() => session.LoadStoredRows(T, [Row(1, Int(first), second is null ? SqlValue.Null : Int((long)second))]));

        Assert.AreEqual(expected, error.Message);
        Assert.AreEqual(string.Empty, RowsOf(session, "SELECT * FROM t"));
    }

    [TestMethod]
    public void LoadStoredRows_KeysThatAreOneInTheTable_KeepsTheFirstAndRefusesTheSecond()
    {
        SqlSession session = NewSession("CREATE TABLE t(a INTEGER PRIMARY KEY, b) WITHOUT ROWID");

        SqlException error = Assert.ThrowsExactly<SqlException>(() => session.LoadStoredRows(T, [Row(1, Int(5), Int(1)), Row(2, SqlValue.FromText("5"), Int(2))]));

        Assert.AreEqual("two rows have the same PRIMARY KEY", error.Message);
        Assert.AreEqual("5,1", RowsOf(session, "SELECT * FROM t"));
    }

    [TestMethod]
    public void LoadStoredRows_MissingTable_OpensNoTransaction()
    {
        SqlSession session = NewSession();

        SqlException error = Assert.ThrowsExactly<SqlException>(() => session.LoadStoredRows(T, []));

        Assert.AreEqual("no such table: main.t", error.Message);
        Assert.IsFalse(session.IsInTransaction);
    }

    // The message of the first statement that fails, after which none runs; null when every one works.
    private static string? FirstErrorOf(SqlSession session, string script)
    {
        try
        {
            Array.ForEach(script.Split("; "), statement => session.Execute(statement));
            return null;
        }
        catch (SqlException error)
        {
            return error.Message;
        }
    }

    private static SqlTableRow Row(long rowId, params SqlValue[] values) => new(rowId, values);

    private static SqlValue Int(long value) => SqlValue.FromInteger(value);
}
