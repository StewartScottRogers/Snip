using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Session;
using Snip.Csvkit.Sql.Storage;
using static Snip.Csvkit.Sql.UnitTests.Session.SessionQueries;

namespace Snip.Csvkit.Sql.UnitTests.Session;

/// <summary>
/// The session: statements as CPython 3.14.0's <c>sqlite3</c> runs them (<c>_pysqlite_query_execute</c> in
/// <c>Modules/_sqlite/cursor.c</c> and <c>pysqlite_statement_create</c> in <c>Modules/_sqlite/statement.c</c>), as
/// csvkit 2.2.0's <c>csvsql.py</c> and <c>sql2csv.py</c> read them.
/// </summary>
[TestClass]
public sealed class SqlSessionTests
{
    private static readonly SqlQualifiedName T = new(null, "t");

    [TestMethod]
    public void Execute_CreateInsertSelect_ReadsRowsAndColumnNamesBack()
    {
        SqlSession session = new(new SteppingClock());

        session.Execute("CREATE TABLE t(a INTEGER, b TEXT)");
        SqlResult inserted = session.Execute("INSERT INTO t VALUES (1, 'x'), (2, NULL);");
        SqlResult selected = session.Execute("SELECT a, b AS \"the b\", a + 1 FROM t");

        Assert.AreEqual(2, inserted.RowsAffected);
        CollectionAssert.AreEqual(new[] { "a", "the b", "a + 1" }, selected.ColumnNames.ToArray());
        Assert.HasCount(2, selected.Rows);
        Assert.AreEqual(1L, selected.Rows[0][0].Integer);
        Assert.AreEqual("x", selected.Rows[0][1].Text);
        Assert.IsTrue(selected.Rows[1][1].IsNull);
        Assert.AreEqual(3L, selected.Rows[1][2].Integer);
    }

    /// <summary>csvsql.py and sql2csv.py write a header only when <c>rows.returns_rows</c>.</summary>
    [TestMethod]
    [DataRow("SELECT a FROM t", true, 0)]
    [DataRow("SELECT a FROM t WHERE 0", true, 0, DisplayName = "A SELECT with no rows still returns rows")]
    [DataRow("VALUES (1)", true, 0)]
    [DataRow("WITH c AS (SELECT 1) SELECT * FROM c", true, 0)]
    [DataRow("CREATE TABLE u(a)", false, 0)]
    [DataRow("DROP TABLE t", false, 0)]
    [DataRow("CREATE INDEX i ON t(a)", false, 0)]
    [DataRow("INSERT INTO t VALUES (3)", false, 1)]
    [DataRow("UPDATE t SET a = 9", false, 2)]
    [DataRow("DELETE FROM t", false, 2)]
    [DataRow("INSERT INTO t VALUES (3) RETURNING a", true, 1, DisplayName = "lang_returning")]
    [DataRow("DELETE FROM t WHERE 0 RETURNING a", true, 0, DisplayName = "RETURNING with no rows still returns rows")]
    [DataRow("COMMIT", false, 0)]
    public void Execute_Statement_SaysWhetherItReturnsRows(string sql, bool returnsRows, int rowsAffected)
    {
        SqlSession session = NewSession("CREATE TABLE t(a)", "INSERT INTO t VALUES (1), (2)");

        SqlResult result = session.Execute(sql);

        Assert.AreEqual(returnsRows, result.ReturnsRows);
        Assert.AreEqual(rowsAffected, result.RowsAffected);
    }

    [TestMethod]
    public void Execute_Returning_GivesColumnNamesAndRows()
    {
        SqlSession session = NewSession("CREATE TABLE t(a, b)", "INSERT INTO t VALUES (1, 2), (3, 4)");

        SqlResult result = session.Execute("UPDATE t SET b = b + 1 RETURNING a, b AS n");

        CollectionAssert.AreEqual(new[] { "a", "n" }, result.ColumnNames.ToArray());
        Assert.HasCount(2, result.Rows);
        Assert.AreEqual(5L, result.Rows[1][1].Integer);
        Assert.IsTrue(session.IsInTransaction);
    }

    [TestMethod]
    public void Execute_SelectOverNoRows_KeepsItsColumnNames()
    {
        SqlResult result = NewSession("CREATE TABLE t(a, b)").Execute("SELECT * FROM t");

        CollectionAssert.AreEqual(new[] { "a", "b" }, result.ColumnNames.ToArray());
        Assert.IsEmpty(result.Rows);
    }

    /// <summary>Grouping, compound SELECTs, WITH and the built-in functions are all plugged in.</summary>
    [TestMethod]
    [DataRow("SELECT a % 2, count(*), sum(a) FROM t GROUP BY 1 HAVING count(*) > 1", "1,2,4")]
    [DataRow("SELECT a FROM t EXCEPT SELECT 2", "1;3")]
    [DataRow("WITH c(n) AS (SELECT max(a) FROM t) SELECT n, upper('x') FROM c", "3,X")]
    [DataRow("SELECT date('2024-02-29', '+1 day')", "2024-03-01")]
    public void Execute_Select_RunsThroughEveryStage(string sql, string expected)
    {
        SqlSession session = NewSession("CREATE TABLE t(a)", "INSERT INTO t VALUES (1), (2), (3)");

        string rows = RowsOf(session, sql);

        Assert.AreEqual(expected, rows);
    }

    /// <summary>Each stage's own error reaches the caller: the same type and text, with nothing wrapped around it.</summary>
    [TestMethod]
    [DataRow("SELECT 'open", "unrecognized token: \"'open\"", DisplayName = "Lexing")]
    [DataRow("SELECT FROM t", "near \"FROM\": syntax error", DisplayName = "Parsing")]
    [DataRow("SELECT", "incomplete input", DisplayName = "Parsing at the end")]
    [DataRow("SELECT 1 1", "near \"1\": syntax error", DisplayName = "After a whole statement")]
    [DataRow("SELECT nope FROM t", "no such column: nope", DisplayName = "Names")]
    [DataRow("SELECT abs(-9223372036854775808)", "integer overflow", DisplayName = "Functions")]
    [DataRow("CREATE TABLE t(a)", "table t already exists", DisplayName = "DDL")]
    [DataRow("INSERT INTO t VALUES (1)", "UNIQUE constraint failed: t.a", DisplayName = "DML")]
    [DataRow("ROLLBACK TO s", "no such savepoint: s", DisplayName = "Transactions")]
    public void Execute_Error_ReachesTheCallerUnchanged(string sql, string expected)
    {
        SqlSession session = NewSession("CREATE TABLE t(a UNIQUE)", "INSERT INTO t VALUES (1)");

        SqlException error = Assert.ThrowsExactly<SqlException>(() => session.Execute(sql));

        Assert.AreEqual(expected, error.Message);
        Assert.IsNull(error.InnerException);
    }

    /// <summary>statement.c compiles the first statement, then refuses anything but white space and comments after it.</summary>
    [TestMethod]
    [DataRow("INSERT INTO t VALUES (1); SELECT 1", "You can only execute one statement at a time.")]
    [DataRow("INSERT INTO t VALUES (1);;", "You can only execute one statement at a time.")]
    [DataRow("INSERT INTO t VALUES (1); 'open", "You can only execute one statement at a time.", DisplayName = "The rest is not compiled")]
    [DataRow("INSERT INTO; SELECT 1", "near \";\": syntax error", DisplayName = "The first statement's error comes first")]
    public void Execute_SecondStatement_IsRefusedAndNothingRuns(string sql, string expected)
    {
        SqlSession session = NewSession("CREATE TABLE t(a)");

        string error = ErrorOf(session, sql);

        Assert.AreEqual(expected, error);
        Assert.IsFalse(session.IsInTransaction);
        Assert.AreEqual("0", RowsOf(session, "SELECT count(*) FROM t"));
    }

    [TestMethod]
    [DataRow("SELECT 1;")]
    [DataRow("SELECT 1; -- done\n /* really */ ")]
    [DataRow("/* first */ ; SELECT 1")]
    public void Execute_SemicolonsAndCommentsAround_RunTheStatement(string sql)
    {
        string rows = RowsOf(NewSession(), sql);

        Assert.AreEqual("1", rows);
    }

    /// <summary>csvsql.py runs every piece of --before-insert, the blank one after a trailing delimiter included.</summary>
    [TestMethod]
    [DataRow("")]
    [DataRow(" \n")]
    [DataRow("-- nothing")]
    [DataRow(";")]
    public void Execute_NoStatement_ReturnsNoRows(string sql)
    {
        SqlResult result = NewSession().Execute(sql);

        Assert.IsFalse(result.ReturnsRows);
        Assert.IsEmpty(result.Rows);
        Assert.AreEqual(0, result.RowsAffected);
    }

    /// <summary>cursor.c, <c>bind_parameters</c>: exec_driver_sql gives the statement no values.</summary>
    [TestMethod]
    public void Execute_Parameter_IsCPythonsBindingError()
    {
        string error = ErrorOf(NewSession(), "SELECT ?, :name");

        Assert.AreEqual("Incorrect number of bindings supplied. The current statement uses 2, and there are 0 supplied.", error);
    }

    /// <summary>cursor.c begins a transaction when statement.c's <c>is_dml</c> holds: the text's first word decides.</summary>
    [TestMethod]
    [DataRow("INSERT INTO t VALUES (1)", true)]
    [DataRow("/* c */ insert into t values (1)", true)]
    [DataRow("REPLACE INTO t VALUES (1)", true)]
    [DataRow("UPDATE t SET a = 1", true)]
    [DataRow("DELETE FROM t", true)]
    [DataRow("BEGIN", true)]
    [DataRow("SAVEPOINT s", true)]
    [DataRow("WITH c AS (SELECT 1) INSERT INTO t SELECT * FROM c", false)]
    [DataRow("; INSERT INTO t VALUES (1)", false)]
    [DataRow("SELECT * FROM t", false)]
    [DataRow("\"insert\"", false, DisplayName = "A quoted word is no keyword")]
    [DataRow("CREATE TABLE u(a)", false)]
    public void Execute_Statement_OpensATransactionBeforeDmlOnly(string sql, bool expected)
    {
        SqlSession session = NewSession("CREATE TABLE t(a)");

        try
        {
            session.Execute(sql);
        }
        catch (SqlException error)
        {
            Assert.AreEqual("near \"\"insert\"\": syntax error", error.Message);
        }

        Assert.AreEqual(expected, session.IsInTransaction);
    }

    [TestMethod]
    public void Execute_BeginAfterInsert_IsATransactionWithinOne()
    {
        SqlSession session = NewSession("CREATE TABLE t(a)", "INSERT INTO t VALUES (1)");

        string error = ErrorOf(session, "BEGIN");

        Assert.AreEqual("cannot start a transaction within a transaction", error);
    }

    [TestMethod]
    public void Rollback_AfterCommit_UndoesOnlyLaterChanges()
    {
        SqlSession session = NewSession("CREATE TABLE t(a)", "INSERT INTO t VALUES (1)");

        session.Commit();
        session.Execute("INSERT INTO t VALUES (2)");
        session.Execute("INSERT INTO t VALUES (3)");
        session.Rollback();

        Assert.IsFalse(session.IsInTransaction);
        Assert.AreEqual("1", RowsOf(session, "SELECT a FROM t"));
    }

    [TestMethod]
    public void CommitAndRollback_NoTransaction_DoNothing()
    {
        SqlSession session = NewSession("CREATE TABLE t(a)");

        session.Commit();
        session.Rollback();

        Assert.IsFalse(session.IsInTransaction);
        Assert.IsTrue(session.Catalogue.TryFindTable(T, out _));
    }

    /// <summary>lang_datefunc.html section 2: one time per statement; the next statement reads the clock again.</summary>
    [TestMethod]
    public void Execute_CurrentTimestamp_ReadsTheClockOncePerStatement()
    {
        SqlSession session = NewSession();

        string first = RowsOf(session, "SELECT CURRENT_TIMESTAMP, CURRENT_TIMESTAMP");
        string second = RowsOf(session, "SELECT CURRENT_TIMESTAMP");

        Assert.AreEqual("2026-12-21 00:00:01,2026-12-21 00:00:01", first);
        Assert.AreEqual("2026-12-21 00:00:02", second);
    }


    /// <summary>lang_datefunc.html section 2: now is the same instant in every row and clause; date(*) and the like are observed.</summary>
    [TestMethod]
    public void Execute_NowInEveryRowAndClause_IsTheStatementTime()
    {
        SqlSession session = NewSession("CREATE TABLE t(a)", "INSERT INTO t VALUES (1), (2)");

        string rows = RowsOf(session, "SELECT datetime('now'), datetime(*) FROM t WHERE datetime() = CURRENT_TIMESTAMP ORDER BY time(*)");

        Assert.AreEqual("2026-12-21 00:00:03,2026-12-21 00:00:03;2026-12-21 00:00:03,2026-12-21 00:00:03", rows);
    }
    [TestMethod]
    public void CreateTable_Columns_KeepTypesAndConstraints()
    {
        SqlSession session = NewSession();

        session.CreateTable(T, [new SqlColumnDefinition("a b", "INTEGER", []), new SqlColumnDefinition("c", "VARCHAR", [new SqlNotNullColumnConstraint(null, null)])]);

        Assert.IsTrue(session.Catalogue.TryFindTable(T, out SqlTableContents? table));
        CollectionAssert.AreEqual(new[] { "a b", "c" }, table.Columns.Select(column => column.Name).ToArray());
        CollectionAssert.AreEqual(new[] { SqlAffinity.Integer, SqlAffinity.Text }, table.Columns.Select(column => column.Affinity).ToArray());
        Assert.AreEqual("NOT NULL constraint failed: t.c", ErrorOf(session, "INSERT INTO t VALUES (1, NULL)"));
        Assert.AreEqual("CREATE TABLE t(\"a b\" INTEGER,c VARCHAR NOT NULL)", session.Catalogue.MainObjects.Single().Sql);
    }

    [TestMethod]
    public void CreateTable_ExistingName_IsSqliteError()
    {
        SqlSession session = NewSession("CREATE TABLE t(a)");

        SqlException error = Assert.ThrowsExactly<SqlException>(() => session.CreateTable(T, [new SqlColumnDefinition("a", string.Empty, [])]));

        Assert.AreEqual("table t already exists", error.Message);
    }

    [TestMethod]
    public void InsertRows_NamedColumns_StoreWithAffinityAndDefaults()
    {
        SqlSession session = NewSession("CREATE TABLE t(a TEXT, b INTEGER, c DEFAULT 'd')");

        int written = session.InsertRows(T, ["b", "a"], [[SqlValue.FromText("7"), SqlValue.FromInteger(8)], [SqlValue.Null, SqlValue.FromText("x")]]);

        Assert.AreEqual(2, written);
        Assert.IsTrue(session.IsInTransaction);
        Assert.AreEqual("text,8,integer,7,d;text,x,null,NULL,d", RowsOf(session, "SELECT typeof(a), a, typeof(b), b, c FROM t"));
    }

    /// <summary>A database file's reader gives each row's own rowid (<c>rowidtable.html</c>).</summary>
    [TestMethod]
    public void InsertRows_RowIdColumn_KeepsTheRowIds()
    {
        SqlSession session = NewSession("CREATE TABLE t(a)");

        session.InsertRows(T, ["rowid", "a"], [[SqlValue.FromInteger(9), SqlValue.FromText("x")], [SqlValue.FromInteger(4), SqlValue.FromText("y")]]);

        Assert.AreEqual("y;x", RowsOf(session, "SELECT a FROM t"));
        session.Execute("DELETE FROM t WHERE rowid = 9");
        Assert.AreEqual("y", RowsOf(session, "SELECT a FROM t"));
    }

    [TestMethod]
    public void InsertRows_OrIgnore_SkipsAndDoesNotCountConflicts()
    {
        SqlSession session = NewSession("CREATE TABLE t(a UNIQUE)");

        int written = session.InsertRows(T, ["a"], [[SqlValue.FromInteger(1)], [SqlValue.FromInteger(1)], [SqlValue.FromInteger(2)]], SqlConflictResolution.Ignore);

        Assert.AreEqual(2, written);
        Assert.AreEqual("1;2", RowsOf(session, "SELECT a FROM t"));
    }

    /// <summary>cursor.c runs executemany's rows one at a time in one transaction, so the caller's rollback undoes them.</summary>
    [TestMethod]
    public void InsertRows_FailingRow_LeavesEarlierRowsInTheOpenTransaction()
    {
        SqlSession session = NewSession("CREATE TABLE t(a UNIQUE)");

        SqlException error = Assert.ThrowsExactly<SqlException>(() => session.InsertRows(T, ["a"], [[SqlValue.FromInteger(1)], [SqlValue.FromInteger(1)]]));
        string before = RowsOf(session, "SELECT a FROM t");
        session.Rollback();

        Assert.AreEqual("UNIQUE constraint failed: t.a", error.Message);
        Assert.AreEqual("1", before);
        Assert.AreEqual(string.Empty, RowsOf(session, "SELECT a FROM t"));
    }

    [TestMethod]
    public void InsertRows_RowOfAnotherLength_IsCPythonsBindingError()
    {
        SqlSession session = NewSession("CREATE TABLE t(a, b)");

        SqlException error = Assert.ThrowsExactly<SqlException>(() => session.InsertRows(T, ["a", "b"], [[SqlValue.Null]]));

        Assert.AreEqual("Incorrect number of bindings supplied. The current statement uses 2, and there are 1 supplied.", error.Message);
    }

    [TestMethod]
    public void InsertRows_MissingTable_OpensNoTransaction()
    {
        SqlSession session = NewSession();

        SqlException error = Assert.ThrowsExactly<SqlException>(() => session.InsertRows(new SqlQualifiedName("main", "t"), ["a"], []));

        Assert.AreEqual("no such table: main.t", error.Message);
        Assert.IsFalse(session.IsInTransaction);
    }

    /// <summary>What an INSERT into a view answers, observed through csvsql's <c>executemany</c> (SQLite 3.46.1) and the sqlite3 3.50.4 shell.</summary>
    [TestMethod]
    [DataRow("CREATE VIEW t AS SELECT 1 AS a", "cannot modify t because it is a view")]
    [DataRow("CREATE TEMP VIEW t AS SELECT a FROM gone", "no such table: gone")]
    public void InsertRows_View_IsRefusedAndOpensNoTransaction(string createView, string expected)
    {
        SqlSession session = NewSession(createView);

        SqlException error = Assert.ThrowsExactly<SqlException>(() => session.InsertRows(T, ["a"], [[SqlValue.Null]]));

        Assert.AreEqual(expected, error.Message);
        Assert.IsFalse(session.IsInTransaction);
    }

    /// <summary>Whether <c>PRAGMA schema.table_info(name)</c> returned rows in the sqlite3 3.50.4 shell.</summary>
    [TestMethod]
    [DataRow("main", "T", true)]
    [DataRow("temp", "t", false)]
    [DataRow("main", "V", true)]
    [DataRow("main", "a \"q\" [x]", true)]
    [DataRow("temp", "tv", true)]
    [DataRow("main", "tv", false)]
    [DataRow("main", "i", false, DisplayName = "An index is neither")]
    [DataRow("main", "sqlite_schema", true)]
    [DataRow("main", "sqlite_temp_master", false)]
    [DataRow("nope", "t", false)]
    public void HasTableOrView_Name_IsFoundInItsSchema(string schema, string name, bool expected)
    {
        SqlSession session = NewSession(
            "CREATE TABLE t(a)",
            "CREATE INDEX i ON t(a)",
            "CREATE VIEW v AS SELECT a FROM t",
            "CREATE VIEW \"a \"\"q\"\" [x]\" AS SELECT 1",
            "CREATE TEMP VIEW tv AS SELECT a FROM t");

        bool found = session.HasTableOrView(new SqlQualifiedName(schema, name));

        Assert.AreEqual(expected, found);
    }

    /// <summary>The PRAGMA compiles a view's SELECT, whose error it gives (observed, sqlite3 3.50.4).</summary>
    [TestMethod]
    [DataRow("CREATE VIEW v AS SELECT a FROM gone", "no such table: main.gone")]
    [DataRow("CREATE VIEW v AS SELECT a FROM v", "view v is circularly defined")]
    [DataRow("CREATE VIEW v AS SELECT nope", "no such column: nope")]
    public void HasTableOrView_ViewThatDoesNotCompile_IsItsError(string createView, string expected)
    {
        SqlSession session = NewSession(createView);

        SqlException error = Assert.ThrowsExactly<SqlException>(() => session.HasTableOrView(new SqlQualifiedName("main", "v")));

        Assert.AreEqual(expected, error.Message);
    }

    [TestMethod]
    public void Members_NullOrEmptyArgument_Throw()
    {
        SqlSession session = NewSession("CREATE TABLE t(a)");

        Assert.ThrowsExactly<ArgumentNullException>(() => new SqlSession(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => session.Execute(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => session.CreateTable(null!, []));
        Assert.ThrowsExactly<ArgumentNullException>(() => session.CreateTable(T, null!));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => session.CreateTable(T, []));
        Assert.ThrowsExactly<ArgumentNullException>(() => session.HasTableOrView(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => session.InsertRows(null!, ["a"], []));
        Assert.ThrowsExactly<ArgumentNullException>(() => session.InsertRows(T, null!, []));
        Assert.ThrowsExactly<ArgumentNullException>(() => session.InsertRows(T, ["a"], null!));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => session.InsertRows(T, [], []));
    }
}
