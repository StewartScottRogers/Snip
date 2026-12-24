using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Execution.Statements;
using static Snip.Csvkit.Sql.UnitTests.Execution.Statements.StatementScripts;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>
/// STRICT tables: sqlite.org <c>stricttables.html</c>, SQLite 3.50.4 documentation. Messages, stored values and the order
/// things are checked in were observed from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlStrictTypeTests
{
    private const string EveryType = "CREATE TABLE s(a int, b Integer, c real, d text, e blob, f any) STRICT;";

    [TestMethod]
    [DataRow("a", "missing datatype for t.a")]
    [DataRow("a INT, b", "missing datatype for t.b")]
    [DataRow("a blah", "unknown datatype for t.a: \"blah\"")]
    [DataRow("a INTEGER(5)", "unknown datatype for t.a: \"INTEGER(5)\"")]
    [DataRow("a VARCHAR", "unknown datatype for t.a: \"VARCHAR\"")]
    [DataRow("a DOUBLE", "unknown datatype for t.a: \"DOUBLE\"")]
    [DataRow("a NUMERIC", "unknown datatype for t.a: \"NUMERIC\"")]
    [DataRow("a \"INT \"", "unknown datatype for t.a: \"INT \"")]
    [DataRow("a \"FO\"\"O\"", "unknown datatype for t.a: \"FO\"O\"")]
    [DataRow("a \"\"", "unknown datatype for t.a: \"\"", DisplayName = "Quotes around nothing are a type")]
    [DataRow("a, b FOO", "missing datatype for t.a", DisplayName = "The first column that is wrong")]
    [DataRow("a FOO, b", "unknown datatype for t.a: \"FOO\"")]
    [DataRow("a FOO CHECK(zz>1)", "unknown datatype for t.a: \"FOO\"", DisplayName = "Before a CHECK's names")]
    [DataRow("a FOO CHECK((SELECT 1))", "unknown datatype for t.a: \"FOO\"")]
    [DataRow("a INT CHECK(zz>1)", "no such column: zz")]
    [DataRow("a FOO, UNIQUE(zz)", "no such column: zz", DisplayName = "After a constraint's columns")]
    [DataRow("a FOO, UNIQUE(a) ON CONFLICT IGNORE, UNIQUE(a) ON CONFLICT REPLACE", "conflicting ON CONFLICT clauses specified")]
    [DataRow("a FOO COLLATE nope", "no such collation sequence: nope")]
    [DataRow("a FOO DEFAULT (b)", "default value of column [a] is not constant")]
    [DataRow("a FOO PRIMARY KEY AUTOINCREMENT", "AUTOINCREMENT is only allowed on an INTEGER PRIMARY KEY")]
    [DataRow("a FOO PRIMARY KEY, b INT PRIMARY KEY", "table \"t\" has more than one primary key")]
    [DataRow("a, a", "duplicate column name: a")]
    [DataRow("a INT, PRIMARY KEY(rowid)", "no such column: rowid")]
    public void Create_ColumnsThatAreWrong_IsSqliteError(string columns, string expected)
    {
        SqlStatementExecutor database = NewDatabase();

        string error = ErrorOf(database, $"CREATE TABLE t({columns}) STRICT");

        Assert.AreEqual(expected, error);
        Assert.IsEmpty(database.Catalogue.MainObjects);
    }

    // The CHECKs come last for an ordinary table too.
    [TestMethod]
    public void Create_OrdinaryTableWithTwoFaults_LooksUpItsConstraintsBeforeItsChecks()
    {
        Assert.AreEqual("no such column: yy", ErrorOf("CREATE TABLE x(a CHECK(zz>1), UNIQUE(yy))"));
    }

    [TestMethod]
    [DataRow("CREATE TABLE t(a INT) WITHOUT ROWID, STRICT")]
    [DataRow("CREATE TABLE t(a INT PRIMARY KEY) STRICT, WITHOUT ROWID")]
    public void Create_WithoutRowIdToo_IsNotSupportedYet(string sql)
    {
        Assert.AreEqual("WITHOUT ROWID tables are not supported yet", ErrorOf(sql));
    }

    [TestMethod]
    [DataRow("CREATE TABLE t(\"a\" \"INT\", 'b' [ANY], c `text`) strict")]
    [DataRow("CREATE TABLE t(a INT NOT NULL, b TEXT) StRiCt, STRICT")]
    public void Create_Table_KeepsItsText(string sql)
    {
        SqlStatementExecutor database = NewDatabase();

        Run(database, sql);

        Assert.AreEqual(sql, database.Catalogue.MainObjects.Single().Sql);
    }

    [TestMethod]
    public void Insert_ValuesOfOtherTypesThatConvert_AreStoredAsTheColumnsType()
    {
        string transcript = Run(EveryType
            + "INSERT INTO s VALUES('12','13',14,15,x'16','17'),(1.0,2.0,'3',4.5,NULL,5.0),('1e2',' 7 ','1.5',9.0,x'',x'00');"
            + "SELECT * FROM s; SELECT typeof(f) FROM s");

        Assert.AreEqual("12,13,14.0,'15',X'16','17'\n1,2,3.0,'4.5',NULL,5.0\n100,7,1.5,'9.0',X'',X'00'\n'text'\n'real'\n'blob'", transcript);
    }

    [TestMethod]
    [DataRow("a", "'x'", "TEXT value in INT")]
    [DataRow("a", "''", "TEXT value in INT")]
    [DataRow("a", "'0x10'", "TEXT value in INT")]
    [DataRow("a", "1.5", "REAL value in INT")]
    [DataRow("a", "'1.5'", "REAL value in INT")]
    [DataRow("a", "1e30", "REAL value in INT")]
    [DataRow("a", "'9223372036854775808'", "REAL value in INT")]
    [DataRow("a", "x'31'", "BLOB value in INT")]
    [DataRow("b", "'x'", "TEXT value in INTEGER")]
    [DataRow("c", "'x'", "TEXT value in REAL")]
    [DataRow("c", "x'31'", "BLOB value in REAL")]
    [DataRow("d", "x'31'", "BLOB value in TEXT")]
    [DataRow("e", "'x'", "TEXT value in BLOB")]
    [DataRow("e", "1", "INT value in BLOB")]
    [DataRow("e", "1.5", "REAL value in BLOB")]
    public void Write_ValueOfAnotherType_IsSqliteError(string column, string value, string expected)
    {
        SqlStatementExecutor database = NewDatabase();
        Run(database, EveryType + "INSERT INTO s(f) VALUES(0)");
        string message = $"cannot store {expected} column s.{column}";

        SqlException error = Assert.ThrowsExactly<SqlException>(() => database.Execute(Parse($"INSERT INTO s({column}) VALUES({value})")[0]));

        Assert.AreEqual(message, error.Message);
        Assert.AreEqual(PythonSqliteErrorClass.IntegrityError, error.PythonClass);
        Assert.AreEqual(message, ErrorOf(database, $"UPDATE s SET {column} = {value}"));
        Assert.AreEqual("1,NULL,NULL,NULL,NULL,NULL,0", Dump(database, "s"));
    }

    /// <summary>The first column of the table, not of the statement, is the one named.</summary>
    [TestMethod]
    public void Insert_TwoValuesOfOtherTypes_NamesTheTablesFirst()
    {
        Assert.AreEqual("cannot store TEXT value in INT column s.a", ErrorOf(EveryType + "INSERT INTO s(b, a) VALUES('x', 'y')"));
    }

    /// <summary>
    /// Every OR is ABORT for a type: IGNORE does not skip the row, FAIL keeps no earlier one, and ROLLBACK leaves the open
    /// transaction. After BEGIN the shell keeps the rows before the failure where nothing else could abort the statement (ADR-0351).
    /// </summary>
    [TestMethod]
    [DataRow("")]
    [DataRow("OR ABORT ")]
    [DataRow("OR FAIL ")]
    [DataRow("OR IGNORE ")]
    [DataRow("OR REPLACE ")]
    [DataRow("OR ROLLBACK ")]
    public void Write_ValueOfAnotherTypeUnderAnyOr_UndoesTheStatement(string or)
    {
        const string error = "error: cannot store TEXT value in INT column n.k\n";

        string transcript = Run(
            "CREATE TABLE n(a INT NOT NULL, k INT UNIQUE) STRICT; INSERT INTO n VALUES(1,1),(2,2);"
            + $"INSERT {or}INTO n VALUES(4,4),(1,'x'),(5,5); SELECT * FROM n;"
            + $"UPDATE {or}n SET k = CASE a WHEN 2 THEN 'x' ELSE 9 END; SELECT * FROM n;"
            + $"BEGIN; INSERT INTO n VALUES(6,6); INSERT {or}INTO n VALUES(4,4),(1,'x'); SELECT * FROM n; COMMIT");

        Assert.AreEqual($"{error}1,1\n2,2\n{error}1,1\n2,2\n{error}1,1\n2,2\n6,6", transcript);
    }

    [TestMethod]
    [DataRow("a INT NOT NULL, b INT NOT NULL", "INSERT INTO t VALUES('x', NULL)", "NOT NULL constraint failed: t.b", DisplayName = "NOT NULL first")]
    [DataRow("a INT CHECK(a>0), b INT", "INSERT INTO t VALUES(-1, 'x')", "cannot store TEXT value in INT column t.b", DisplayName = "Then types, before CHECK")]
    [DataRow("a INT CHECK(typeof(a)<>'integer'), b INT", "INSERT INTO t VALUES('1', 1)", "CHECK constraint failed: typeof(a)<>'integer'", DisplayName = "A CHECK sees the converted value")]
    [DataRow("a INTEGER PRIMARY KEY, b INT", "INSERT INTO t VALUES(1, 1); INSERT INTO t VALUES(1, 'x')", "UNIQUE constraint failed: t.a", DisplayName = "The rowid before types")]
    [DataRow("a INTEGER PRIMARY KEY, b INT CHECK(b>0)", "INSERT INTO t VALUES(1, 1); INSERT INTO t VALUES(1, 'x')", "cannot store TEXT value in INT column t.b", DisplayName = "Not when a CHECK had them checked")]
    [DataRow("a INT, b INT UNIQUE", "INSERT INTO t VALUES(1, 1); INSERT INTO t VALUES('x', 1)", "cannot store TEXT value in INT column t.a", DisplayName = "Types before UNIQUE")]
    [DataRow("a INTEGER PRIMARY KEY, b INT", "INSERT INTO t VALUES('x', 'x')", "datatype mismatch")]
    [DataRow("a INTEGER PRIMARY KEY, b INT", "INSERT INTO t VALUES(1, 1); UPDATE t SET a = NULL", "datatype mismatch")]
    [DataRow("a INTEGER PRIMARY KEY DESC, b INT", "INSERT INTO t VALUES('x', 1)", "cannot store TEXT value in INTEGER column t.a")]
    [DataRow("a INT DEFAULT 'x', b INT", "INSERT INTO t(b) VALUES(1)", "cannot store TEXT value in INT column t.a", DisplayName = "A DEFAULT")]
    [DataRow("a INT NOT NULL DEFAULT 'x', b INT", "INSERT OR REPLACE INTO t VALUES(NULL, 1)", "cannot store TEXT value in INT column t.a", DisplayName = "A DEFAULT that REPLACE gives")]
    [DataRow("a INT, b INT", "CREATE TABLE o(q); INSERT INTO o VALUES(1), ('x'); INSERT INTO t SELECT q, 1 FROM o", "cannot store TEXT value in INT column t.a", DisplayName = "INSERT ... SELECT")]
    [DataRow("a INT, b INT", "INSERT INTO t VALUES(1, 1); UPDATE t SET b = q FROM (SELECT 'x' AS q)", "cannot store TEXT value in INT column t.b", DisplayName = "UPDATE FROM")]
    [DataRow("a INT, b TEXT", "INSERT INTO t VALUES(1, x'00') RETURNING a", "cannot store BLOB value in TEXT column t.b")]
    public void Write_RowWithAFault_FailsInSqlitesOrder(string columns, string script, string expected)
    {
        Assert.AreEqual(expected, ErrorOf($"CREATE TABLE t({columns}) STRICT; {script}"));
    }

    /// <summary>stricttables.html 2: the PRIMARY KEY's columns are NOT NULL, but a NULL INTEGER PRIMARY KEY takes the next rowid.</summary>
    [TestMethod]
    [DataRow("a INT PRIMARY KEY, b ANY", "INSERT INTO t(b) VALUES(1)", "error: NOT NULL constraint failed: t.a")]
    [DataRow("a INT PRIMARY KEY NULL, b ANY", "INSERT INTO t(b) VALUES(1)", "error: NOT NULL constraint failed: t.a")]
    [DataRow("a INT PRIMARY KEY ON CONFLICT IGNORE, b ANY", "INSERT INTO t(b) VALUES(1)", "error: NOT NULL constraint failed: t.a", DisplayName = "The key's ON CONFLICT is not for NULL")]
    [DataRow("a INT NOT NULL ON CONFLICT IGNORE PRIMARY KEY, b ANY", "INSERT INTO t(b) VALUES(1); SELECT * FROM t", "")]
    [DataRow("a INT PRIMARY KEY, b ANY", "INSERT OR IGNORE INTO t(b) VALUES(1); SELECT * FROM t", "")]
    [DataRow("a INT PRIMARY KEY DEFAULT 5, b ANY", "INSERT OR REPLACE INTO t VALUES(NULL, 1); SELECT * FROM t", "5,1")]
    [DataRow("a INTEGER PRIMARY KEY DESC, b ANY", "INSERT INTO t(b) VALUES(1)", "error: NOT NULL constraint failed: t.a")]
    [DataRow("a TEXT, b ANY, PRIMARY KEY(b, a COLLATE NOCASE)", "INSERT INTO t VALUES(NULL, NULL); INSERT INTO t VALUES(NULL, 1)", "error: NOT NULL constraint failed: t.a\nerror: NOT NULL constraint failed: t.a")]
    [DataRow("a INT UNIQUE, b ANY", "INSERT INTO t VALUES(NULL, 1); SELECT * FROM t", "NULL,1", DisplayName = "UNIQUE alone allows NULL")]
    [DataRow("a INTEGER PRIMARY KEY, b ANY", "INSERT INTO t VALUES(NULL, 1), ('7', '7'); SELECT * FROM t", "1,1\n7,'7'")]
    [DataRow("a INTEGER, b ANY, PRIMARY KEY(a)", "INSERT INTO t VALUES(NULL, 1); SELECT * FROM t", "1,1")]
    public void Insert_NullInThePrimaryKey_IsRefusedOrTheNextRowId(string columns, string script, string expected)
    {
        Assert.AreEqual(expected, Run($"CREATE TABLE t({columns}) STRICT; {script}"));
    }

    [TestMethod]
    [DataRow("INSERT INTO k VALUES(1,'x',3) ON CONFLICT(id) DO NOTHING", "")]
    [DataRow("INSERT INTO k VALUES(1,'x',3) ON CONFLICT DO NOTHING", "")]
    [DataRow("INSERT OR IGNORE INTO k VALUES(1,'x',3)", "")]
    [DataRow("INSERT INTO k VALUES(1,'x',3) ON CONFLICT(id) DO UPDATE SET v = 77 RETURNING *", "1,77,1")]
    [DataRow("INSERT INTO k VALUES(1,'5',3) ON CONFLICT(id) DO UPDATE SET v = excluded.v || '0' RETURNING *", "1,50,1")]
    [DataRow("INSERT INTO k VALUES(1,5,3) ON CONFLICT(id) DO UPDATE SET v = 'x'", "error: cannot store TEXT value in INT column k.v")]
    [DataRow("INSERT INTO k VALUES(1,'x',1) ON CONFLICT(u) DO NOTHING", "error: cannot store TEXT value in INT column k.v", DisplayName = "u is checked before the rowid, so types come first")]
    [DataRow("INSERT INTO k VALUES(9,'x',1) ON CONFLICT DO NOTHING", "error: cannot store TEXT value in INT column k.v")]
    [DataRow("INSERT OR REPLACE INTO k VALUES(1,'x',3); SELECT * FROM k", "error: cannot store TEXT value in INT column k.v\n1,1,1\n2,2,2", DisplayName = "The replaced row is back")]
    public void Insert_ConflictAndAnotherType_ActsInSqlitesOrder(string sql, string expected)
    {
        string transcript = Run("CREATE TABLE k(id INTEGER PRIMARY KEY, v INT, u INT UNIQUE) STRICT; INSERT INTO k VALUES(1,1,1),(2,2,2); " + sql);

        Assert.AreEqual(expected, transcript);
    }

    /// <summary>An ANY column of an ordinary table has NUMERIC affinity; of a STRICT one, none.</summary>
    [TestMethod]
    public void Any_StrictTable_ConvertsAndComparesNothing()
    {
        string transcript = Run(
            "CREATE TABLE o(f ANY); INSERT INTO o VALUES('010'); SELECT f, f = 10, f = '010' FROM o;"
            + "CREATE TABLE s(f ANY UNIQUE) STRICT; INSERT INTO s VALUES('010'),(10),('10'); SELECT f, f = 10, f = '010' FROM s;"
            + "INSERT INTO s VALUES(10.0); UPDATE s SET f = 5.0 WHERE f = 10; SELECT typeof(f) FROM s;"
            + "CREATE TABLE c AS SELECT f FROM s; SELECT sql FROM sqlite_schema WHERE name = 'c'");

        Assert.AreEqual(
            "10,1,1\n'010',0,1\n10,1,0\n'10',0,0\nerror: UNIQUE constraint failed: s.f\n'text'\n'real'\n'text'\n'CREATE TABLE c(f)'",
            transcript);
    }

    [TestMethod]
    public void Create_StrictTable_IsNamedInErrorsAsItWasDeclared()
    {
        SqlStatementExecutor database = NewDatabase();

        Run(database, "CREATE TEMP TABLE \"My T\"(\"c D\" iNt) STRICT");

        Assert.AreEqual("cannot store TEXT value in INT column My T.c D", ErrorOf(database, "INSERT INTO \"my t\" VALUES('x')"));
        Assert.IsNull(database.Catalogue.FindTable(new SqlQualifiedName("main", "My T")));
    }
}
