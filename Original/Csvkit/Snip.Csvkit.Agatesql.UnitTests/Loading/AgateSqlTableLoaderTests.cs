using System.Globalization;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Agatesql.Tables;
using Snip.Csvkit.Sql.Errors;
using Snip.Csvkit.Sql.Session;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Agatesql.Loading;

/// <summary>Pins agate-sql 0.7.3's <c>to_sql</c> (<c>agatesql/table.py</c> lines 241-310) by reading the loaded tables back through SELECT.</summary>
[TestClass]
public sealed class AgateSqlTableLoaderTests
{
    private static readonly AgateSqlLoadOptions Defaults = new();

    /// <summary>
    /// The stored value and <c>typeof()</c> of each column type, from the declared types' affinities (sqlite.org
    /// <c>datatype3.html</c> section 3.1): FLOAT is REAL, VARCHAR is TEXT, and BOOLEAN, DATE, TIMESTAMP and DATETIME are
    /// NUMERIC, which keeps text that is not a number.
    /// </summary>
    [TestMethod]
    [DataRow("text", "Chicago Reader|text", "Row with blanks|text")]
    [DataRow("date", "1971-01-01|text", "NULL|null")]
    [DataRow("integer", "40|real", "NULL|null")]
    [DataRow("boolean", "1|integer", "NULL|null")]
    [DataRow("float", "1|real", "NULL|null")]
    [DataRow("time", "1970-01-01 04:14:00.000000|text", "NULL|null")]
    [DataRow("datetime", "1971-01-01 04:14:00.000000|text", "NULL|null")]
    [DataRow("empty_column", "NULL|null", "NULL|null")]
    public void Load_EveryColumnType_StoresItsValueAndClass(string column, string first, string last)
    {
        SqlSession session = NewSession();

        AgateSqlTableLoader.Load(AgateTables.TestfixedConverted(), session, new AgateSqlTableOptions("t"), Defaults);

        string[] rows = Query(session, $"SELECT \"{column}\", typeof(\"{column}\") FROM t");
        Assert.HasCount(4, rows);
        Assert.AreEqual(first, rows[0]);
        Assert.AreEqual(last, rows[3]);
    }

    /// <summary>A name SQLAlchemy quotes reaches the same table and column in every statement.</summary>
    [TestMethod]
    public void Load_NamesNeedingQuotes_AreQuoted()
    {
        SqlSession session = NewSession();

        AgateSqlTableLoader.Load(OneTextColumn("a \"b\"", "x"), session, new AgateSqlTableOptions("My Table"), Defaults);

        CollectionAssert.AreEqual(new[] { "x" }, Query(session, "SELECT \"a \"\"b\"\"\" FROM \"My Table\""));
    }

    /// <summary>The dialect is the connection's (line 279), so <c>--dialect</c> does not change the table.</summary>
    [TestMethod]
    public void Load_AnotherDialectGiven_StillLoadsAsSqlite()
    {
        SqlSession session = NewSession();
        AgateTable table = AgateTables.Create(["n"], [new AgateNumber()], [AgateTables.Number("2")]);

        AgateSqlTableLoader.Load(table, session, new AgateSqlTableOptions("t") { Dialect = "mysql" }, Defaults);

        CollectionAssert.AreEqual(new[] { "2|real" }, Query(session, "SELECT n, typeof(n) FROM t"));
    }

    /// <summary>The rows are left in an open transaction, which csvsql commits last (csvsql.py line 267); creating opens none.</summary>
    [TestMethod]
    public void Load_Rows_LeavesTheTransactionOpen()
    {
        SqlSession session = NewSession();
        AgateSqlTableLoader.Load(Texts("a"), session, new AgateSqlTableOptions("t"), Defaults with { Insert = false });
        bool openAfterCreate = session.IsInTransaction;

        AgateSqlTableLoader.Load(Texts("a"), session, new AgateSqlTableOptions("t"), Defaults with { Create = false });
        bool openAfterInsert = session.IsInTransaction;
        session.Rollback();

        Assert.IsFalse(openAfterCreate);
        Assert.IsTrue(openAfterInsert);
        Assert.IsEmpty(Query(session, "SELECT * FROM t"));
    }

    /// <summary>Without <c>--create-if-not-exists</c> or <c>--overwrite</c> SQLite refuses the second CREATE TABLE (line 288).</summary>
    [TestMethod]
    public void Load_TableExists_IsAlreadyExists()
    {
        SqlSession session = Loaded("old");

        SqlStatementException error = Assert.ThrowsExactly<SqlStatementException>(() => AgateSqlTableLoader.Load(Texts("new"), session, new AgateSqlTableOptions("t"), Defaults));

        Assert.AreEqual("OperationalError", error.TypeName);
        Assert.AreEqual(
            "(sqlite3.OperationalError) table t already exists\n[SQL: \nCREATE TABLE t (\n\ta VARCHAR NOT NULL\n)\n\n]\n(Background on this error at: https://sqlalche.me/e/21/e3q8)",
            error.Message,
            "SQLAlchemy 2.1.10 exc.py, StatementError._sql_message.");
        CollectionAssert.AreEqual(new[] { "old" }, Query(session, "SELECT a FROM t"));
    }

    /// <summary><c>--no-create</c> (line 284) inserts into the table there is, and fails when there is none.</summary>
    [TestMethod]
    public void Load_NoCreate_InsertsIntoTheExistingTable()
    {
        SqlSession session = Loaded("old");
        AgateSqlLoadOptions noCreate = Defaults with { Create = false };

        AgateSqlTableLoader.Load(Texts("new"), session, new AgateSqlTableOptions("t"), noCreate);
        SqlStatementException error = Assert.ThrowsExactly<SqlStatementException>(() => AgateSqlTableLoader.Load(Texts("new"), session, new AgateSqlTableOptions("u"), noCreate));

        CollectionAssert.AreEqual(new[] { "old", "new" }, Query(session, "SELECT a FROM t"));
        Assert.StartsWith("(sqlite3.OperationalError) no such table: u\n[SQL: INSERT ", error.Message);
    }

    /// <summary><c>--create-if-not-exists</c> (line 288, <c>checkfirst</c>) creates a missing table and keeps an existing one, its rows included.</summary>
    [TestMethod]
    public void Load_CreateIfNotExists_CreatesOnlyAMissingTable()
    {
        SqlSession session = NewSession();
        AgateSqlLoadOptions ifNotExists = Defaults with { CreateIfNotExists = true };

        AgateSqlTableLoader.Load(Texts("first"), session, new AgateSqlTableOptions("t"), ifNotExists);
        AgateSqlTableLoader.Load(Texts("second"), session, new AgateSqlTableOptions("T"), ifNotExists);

        CollectionAssert.AreEqual(new[] { "first", "second" }, Query(session, "SELECT a FROM t"));
    }

    /// <summary><c>--overwrite</c> (lines 285-286) drops the table with its rows and columns, and does nothing when there is none.</summary>
    [TestMethod]
    public void Load_Overwrite_ReplacesTheTable()
    {
        SqlSession session = NewSession();
        AgateSqlLoadOptions overwrite = Defaults with { Overwrite = true };

        AgateSqlTableLoader.Load(Texts("old"), session, new AgateSqlTableOptions("t"), overwrite);
        AgateSqlTableLoader.Load(OneTextColumn("b", "new"), session, new AgateSqlTableOptions("t"), overwrite);

        CollectionAssert.AreEqual(new[] { "new" }, Query(session, "SELECT * FROM t"));
    }

    /// <summary>
    /// <c>has_table</c> with a schema (SQLAlchemy 2.1.10 <c>dialects/sqlite/base.py</c> lines 2425-2436) finds a table
    /// in <c>main</c>, but <c>get_schema_names</c> leaves out <c>temp</c>, so the table there is created again and fails.
    /// </summary>
    [TestMethod]
    public void Load_CreateIfNotExistsInASchema_FindsOnlyMain()
    {
        SqlSession session = NewSession();
        AgateSqlLoadOptions ifNotExists = Defaults with { CreateIfNotExists = true };
        AgateSqlTableOptions main = new("t") { DbSchema = "main" };
        AgateSqlTableOptions temp = new("t") { DbSchema = "temp" };

        AgateSqlTableLoader.Load(Texts("1"), session, main, ifNotExists);
        AgateSqlTableLoader.Load(Texts("2"), session, main, ifNotExists);
        AgateSqlTableLoader.Load(Texts("3"), session, temp, ifNotExists);
        SqlStatementException error = Assert.ThrowsExactly<SqlStatementException>(() => AgateSqlTableLoader.Load(Texts("4"), session, temp, ifNotExists));

        CollectionAssert.AreEqual(new[] { "1", "2" }, Query(session, "SELECT a FROM main.t"));
        CollectionAssert.AreEqual(new[] { "3" }, Query(session, "SELECT a FROM temp.t"));
        Assert.Contains("already exists", error.Message);
    }

    /// <summary>
    /// <c>has_table</c> reads <c>PRAGMA table_info</c>, which lists a view's columns too (SQLAlchemy 2.1.10
    /// <c>dialects/sqlite/base.py</c> lines 2425-2436 and 3131-3156). So <c>checkfirst</c> (<c>sql/ddl.py</c> lines 1407-1418
    /// and 1651-1662) skips CREATE TABLE and SQLite refuses the INSERT, or runs DROP TABLE and SQLite refuses that; with a
    /// schema <c>get_schema_names</c> does not list, neither sees the view. Each error was measured from csvsql 2.2.0.
    /// </summary>
    [TestMethod]
    [DataRow("v", null, false, "cannot modify v because it is a view\n[SQL: INSERT INTO v (a) VALUES (?)]\n[parameters: ('x',)]")]
    [DataRow("V", null, false, "cannot modify v because it is a view\n[SQL: INSERT INTO \"V\" (a) VALUES (?)]\n[parameters: ('x',)]")]
    [DataRow("v", "main", false, "cannot modify v because it is a view\n[SQL: INSERT INTO main.v (a) VALUES (?)]\n[parameters: ('x',)]")]
    [DataRow("v", "MAIN", false, "view v already exists\n[SQL: \nCREATE TABLE \"MAIN\".v (\n\ta VARCHAR NOT NULL\n)\n\n]")]
    [DataRow("tv", null, false, "cannot modify tv because it is a view\n[SQL: INSERT INTO tv (a) VALUES (?)]\n[parameters: ('x',)]")]
    [DataRow("tv", "temp", false, "view tv already exists\n[SQL: \nCREATE TABLE \"temp\".tv (\n\ta VARCHAR NOT NULL\n)\n\n]")]
    [DataRow("a \"q\" [x] 'y'", null, false, "cannot modify a \"q\" [x] 'y' because it is a view\n[SQL: INSERT INTO \"a \"\"q\"\" [x] 'y'\" (a) VALUES (?)]\n[parameters: ('x',)]")]
    [DataRow("v", null, true, "use DROP VIEW to delete view v\n[SQL: \nDROP TABLE v]")]
    [DataRow("V", null, true, "use DROP VIEW to delete view v\n[SQL: \nDROP TABLE \"V\"]")]
    [DataRow("v", "main", true, "use DROP VIEW to delete view v\n[SQL: \nDROP TABLE main.v]")]
    [DataRow("v", "MAIN", true, "view v already exists\n[SQL: \nCREATE TABLE \"MAIN\".v (\n\ta VARCHAR NOT NULL\n)\n\n]")]
    [DataRow("tv", null, true, "use DROP VIEW to delete view tv\n[SQL: \nDROP TABLE tv]")]
    [DataRow("a \"q\" [x] 'y'", null, true, "use DROP VIEW to delete view a \"q\" [x] 'y'\n[SQL: \nDROP TABLE \"a \"\"q\"\" [x] 'y'\"]")]
    public void Load_NameOfAView_IsRefusedAndLeavesTheView(string name, string? schema, bool overwrite, string expected)
    {
        SqlSession session = SessionWith(
            "CREATE TABLE b(a)",
            "CREATE VIEW v AS SELECT a FROM b",
            "CREATE VIEW \"a \"\"q\"\" [x] 'y'\" AS SELECT a FROM b",
            "CREATE TEMP VIEW tv AS SELECT a FROM b");

        AssertRefused(session, name, schema, overwrite, expected);
    }

    /// <summary>
    /// The PRAGMA compiles a view's SELECT, so a broken one is the PRAGMA's error, in <c>main</c> before <c>temp</c>, and
    /// nothing is dropped or created. Measured from csvsql 2.2.0.
    /// </summary>
    [TestMethod]
    [DataRow("CREATE VIEW v AS SELECT a FROM gone", null, "no such table: main.gone\n[SQL: PRAGMA main.table_info(\"v\")]")]
    [DataRow("CREATE VIEW v AS SELECT a FROM gone", "main", "no such table: main.gone\n[SQL: PRAGMA \"main\".table_info(\"v\")]")]
    [DataRow("CREATE VIEW v AS SELECT a FROM v", null, "view v is circularly defined\n[SQL: PRAGMA main.table_info(\"v\")]")]
    [DataRow("CREATE TEMP VIEW v AS SELECT a FROM gone", null, "no such table: gone\n[SQL: PRAGMA temp.table_info(\"v\")]")]
    [DataRow("CREATE VIEW v AS SELECT a FROM gone;CREATE TEMP TABLE v(a)", null, "no such table: main.gone\n[SQL: PRAGMA main.table_info(\"v\")]")]
    public void Load_NameOfABrokenView_IsThePragmasError(string setup, string? schema, string expected)
    {
        AssertRefused(SessionWith(setup.Split(';')), "v", schema, overwrite: false, expected);
        AssertRefused(SessionWith(setup.Split(';')), "v", schema, overwrite: true, expected);
    }

    /// <summary>
    /// A table in <c>main</c> is found before the TEMP view that hides it, which then takes the INSERT or the DROP. Measured
    /// from csvsql 2.2.0.
    /// </summary>
    [TestMethod]
    [DataRow("SELECT a FROM gone", false, "no such table: gone\n[SQL: INSERT INTO v (a) VALUES (?)]\n[parameters: ('x',)]")]
    [DataRow("SELECT 1 AS a", true, "use DROP VIEW to delete view v\n[SQL: \nDROP TABLE v]")]
    public void Load_TempViewOverATable_TakesTheStatement(string select, bool overwrite, string expected)
    {
        SqlSession session = SessionWith("CREATE TABLE v(a)", "CREATE TEMP VIEW v AS " + select);

        AssertRefused(session, "v", null, overwrite, expected);
    }

    /// <summary><c>--prefix 'OR IGNORE'</c> (lines 292-293) skips the row the UNIQUE constraint refuses; without it the load fails.</summary>
    [TestMethod]
    public void Load_PrefixOrIgnore_SkipsARefusedRow()
    {
        AgateSqlTableOptions unique = new("t") { UniqueConstraint = ["a"] };
        SqlSession session = NewSession();

        AgateSqlTableLoader.Load(Texts("x", "x", "y"), session, unique, Defaults with { Prefixes = ["OR IGNORE"] });
        SqlStatementException error = Assert.ThrowsExactly<SqlStatementException>(() => AgateSqlTableLoader.Load(Texts("x"), session, unique, Defaults with { Create = false }));

        CollectionAssert.AreEqual(new[] { "x", "y" }, Query(session, "SELECT a FROM t"));
        Assert.StartsWith("(sqlite3.IntegrityError) UNIQUE constraint failed: t.a\n[SQL: INSERT ", error.Message);
    }

    /// <summary>Several prefixes are joined by a space (SQLAlchemy 2.1.10 <c>sql/compiler.py</c> lines 5587-5595), and SQLite reads them: a wrong one is its syntax error.</summary>
    [TestMethod]
    public void Load_Prefixes_AreTheSqlBetweenInsertAndInto()
    {
        AgateSqlTableOptions unique = new("t") { UniqueConstraint = ["a"] };
        SqlSession session = NewSession();

        AgateSqlTableLoader.Load(Texts("x", "x"), session, unique, Defaults with { Prefixes = ["OR", "REPLACE"] });
        SqlStatementException error = Assert.ThrowsExactly<SqlStatementException>(() => AgateSqlTableLoader.Load(Texts("z"), session, unique, Defaults with { Create = false, Prefixes = ["IGNORE"] }));

        CollectionAssert.AreEqual(new[] { "x" }, Query(session, "SELECT a FROM t"));
        Assert.StartsWith("(sqlite3.OperationalError) near \"IGNORE\": syntax error\n[SQL: INSERT ", error.Message);
    }

    /// <summary>
    /// <c>--chunk-size 2</c> gives each execution two rows (lines 296-303). An execution converts all its values before
    /// it writes any, so a value that cannot be converted in the third row leaves the first two stored; with no chunk
    /// size it leaves none.
    /// </summary>
    [TestMethod]
    public void Load_ChunkSize_InsertsThatManyRowsAtATime()
    {
        AgateTable table = AgateTables.Create(["d"], [new AgateTimeDelta()], [Days(0)], [Days(1)], [Days(2932897)]);
        SqlSession chunked = NewSession();
        SqlSession whole = NewSession();

        Assert.ThrowsExactly<SqlStatementException>(() => AgateSqlTableLoader.Load(table, chunked, new AgateSqlTableOptions("t"), Defaults with { ChunkSize = 2 }));
        Assert.ThrowsExactly<SqlStatementException>(() => AgateSqlTableLoader.Load(table, whole, new AgateSqlTableOptions("t"), Defaults));

        CollectionAssert.AreEqual(new[] { "1970-01-01 00:00:00.000000", "1970-01-02 00:00:00.000000" }, Query(chunked, "SELECT d FROM t"));
        Assert.IsEmpty(Query(whole, "SELECT d FROM t"));
    }

    /// <summary>Every row is stored once, in order, whatever the chunk size.</summary>
    [TestMethod]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    [DataRow(50)]
    public void Load_ChunkSize_StoresEveryRow(int chunkSize)
    {
        SqlSession session = NewSession();

        AgateSqlTableLoader.Load(Texts("1", "2", "3"), session, new AgateSqlTableOptions("t"), Defaults with { ChunkSize = chunkSize });

        CollectionAssert.AreEqual(new[] { "1", "2", "3" }, Query(session, "SELECT a FROM t"));
    }

    /// <summary>
    /// Inserting no rows executes with an empty parameter list, which SQLAlchemy 2.1.10 compiles as <c>DEFAULT
    /// VALUES</c> (<c>sql/compiler.py</c> lines 6567-6568): one row of NULLs. csvsql avoids it by turning insert off.
    /// </summary>
    [TestMethod]
    public void Load_NoRows_InsertsDefaultsUnlessInsertIsOff()
    {
        SqlSession session = NewSession();
        AgateSqlTableOptions nullable = new("t") { Constraints = false };

        AgateSqlTableLoader.Load(Texts(), session, nullable, Defaults with { Insert = false });
        string[] withoutInsert = Query(session, "SELECT a FROM t");
        AgateSqlTableLoader.Load(Texts(), session, nullable, Defaults with { Create = false });

        Assert.IsEmpty(withoutInsert);
        CollectionAssert.AreEqual(new[] { "NULL" }, Query(session, "SELECT a FROM t"));
    }

    /// <summary>A NaN is stored as NULL, which a column with no None refuses: agate's <c>HasNulls</c> made it NOT NULL (line 230).</summary>
    [TestMethod]
    public void Load_NaNInAColumnWithNoNulls_FailsNotNull()
    {
        AgateTable table = AgateTables.Create(["n"], [new AgateNumber()], [AgateTables.Number("NaN")]);

        SqlStatementException error = Assert.ThrowsExactly<SqlStatementException>(() => AgateSqlTableLoader.Load(table, NewSession(), new AgateSqlTableOptions("t"), Defaults));

        Assert.AreEqual(
            "(sqlite3.IntegrityError) NOT NULL constraint failed: t.n\n[SQL: INSERT INTO t (n) VALUES (?)]\n[parameters: (nan,)]\n(Background on this error at: https://sqlalche.me/e/21/gkpj)",
            error.Message);
    }

    /// <summary>A batch of several rows is an <c>executemany</c>, whose error shows every row as bound (SQLAlchemy 2.1.10 <c>sql/util.py</c>, <c>_repr_multi</c>).</summary>
    [TestMethod]
    public void Load_UniqueFailureInABatch_ShowsTheBatchsRows()
    {
        AgateSqlTableOptions unique = new("t") { UniqueConstraint = ["a"] };

        SqlStatementException error = Assert.ThrowsExactly<SqlStatementException>(() => AgateSqlTableLoader.Load(Texts("x", "it's", "x", "y"), NewSession(), unique, Defaults with { ChunkSize = 3 }));

        Assert.AreEqual("IntegrityError", error.TypeName);
        Assert.AreEqual(
            "(sqlite3.IntegrityError) UNIQUE constraint failed: t.a\n[SQL: INSERT INTO t (a) VALUES (?)]\n[parameters: [('x',), (\"it's\",), ('x',)]]\n(Background on this error at: https://sqlalche.me/e/21/gkpj)",
            error.Message);
    }

    /// <summary>
    /// A value the bind processor cannot convert is a <c>StatementError</c> with the rows as agate-sql gave them and no
    /// link (SQLAlchemy 2.1.10 <c>engine/base.py</c> lines 1842-1845, <c>exc.py</c> <c>DBAPIError.instance</c>).
    /// </summary>
    [TestMethod]
    public void Load_TimeDeltaOutOfRange_IsAStatementErrorWithTheUnconvertedRows()
    {
        AgateTable table = AgateTables.Create(["d"], [new AgateTimeDelta()], [Days(1)], [Days(2932897)]);

        SqlStatementException error = Assert.ThrowsExactly<SqlStatementException>(() => AgateSqlTableLoader.Load(table, NewSession(), new AgateSqlTableOptions("t"), Defaults));

        Assert.AreEqual("StatementError", error.TypeName);
        Assert.AreEqual(
            "(builtins.OverflowError) date value out of range\n[SQL: INSERT INTO t (d) VALUES (?)]\n[parameters: [{'d': datetime.timedelta(days=1)}, {'d': datetime.timedelta(days=2932897)}]]",
            error.Message);
    }

    private static SqlSession NewSession() => new(TimeProvider.System);

    private static SqlSession SessionWith(params string[] statements)
    {
        SqlSession session = NewSession();
        foreach (string statement in statements)
        {
            session.Execute(statement);
        }

        return session;
    }

    /// <summary>Loads with <c>--overwrite</c>, or else <c>--create-if-not-exists</c>; checks the error and that the schema is as it was.</summary>
    private static void AssertRefused(SqlSession session, string name, string? schema, bool overwrite, string expected)
    {
        string[] before = SchemaOf(session);
        AgateSqlLoadOptions options = Defaults with { CreateIfNotExists = !overwrite, Overwrite = overwrite };

        SqlStatementException error = Assert.ThrowsExactly<SqlStatementException>(() => AgateSqlTableLoader.Load(Texts("x"), session, new AgateSqlTableOptions(name) { DbSchema = schema }, options));

        Assert.AreEqual($"(sqlite3.OperationalError) {expected}\n(Background on this error at: https://sqlalche.me/e/21/e3q8)", error.Message);
        CollectionAssert.AreEqual(before, SchemaOf(session));
    }

    private static string[] SchemaOf(SqlSession session) =>
        [.. Query(session, "SELECT sql FROM sqlite_schema"), .. Query(session, "SELECT sql FROM sqlite_temp_schema")];

    private static SqlSession Loaded(params string[] values)
    {
        SqlSession session = NewSession();
        AgateSqlTableLoader.Load(Texts(values), session, new AgateSqlTableOptions("t"), Defaults);
        return session;
    }

    private static AgateTable Texts(params string[] values) => OneTextColumn("a", values);

    private static AgateTable OneTextColumn(string name, params string[] values) =>
        AgateTables.Create([name], [new AgateText()], [.. values.Select(value => new object?[] { value })]);

    private static PythonTimeDelta Days(long days) => new(days, 0, 0);

    private static string[] Query(SqlSession session, string sql) =>
        [.. session.Execute(sql).Rows.Select(row => string.Join("|", row.Select(Text)))];

    private static string Text(SqlValue value) => value.StorageClass switch
    {
        SqlStorageClass.Null => "NULL",
        SqlStorageClass.Integer => value.Integer.ToString(CultureInfo.InvariantCulture),
        SqlStorageClass.Real => value.Real.ToString(CultureInfo.InvariantCulture),
        _ => value.Text,
    };
}
