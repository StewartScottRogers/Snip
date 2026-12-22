using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Statements;
using Snip.Csvkit.Sql.Storage;
using static Snip.Csvkit.Sql.UnitTests.Execution.Statements.StatementScripts;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>
/// <c>CREATE TABLE</c>: sqlite.org <c>lang_createtable.html</c> sections 2 (AS SELECT), 3.1 to 3.7 (columns, DEFAULT,
/// COLLATE, PRIMARY KEY, UNIQUE, CHECK) and 3.5 (rowid aliases), and <c>datatype3.html</c> 3.1 (affinity), SQLite 3.50.4
/// documentation. Messages and the rows they leave were observed from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlCreateTableRunTests
{
    [TestMethod]
    [DataRow("CREATE TABLE t(a); CREATE TABLE t(b)", "table t already exists")]
    [DataRow("CREATE TABLE t(a); CREATE TABLE T(b)", "table T already exists", DisplayName = "Observed: the name as written")]
    [DataRow("CREATE TABLE t(a, A)", "duplicate column name: A")]
    [DataRow("CREATE TABLE t(a PRIMARY KEY, b PRIMARY KEY)", "table \"t\" has more than one primary key")]
    [DataRow("CREATE TABLE t(a PRIMARY KEY, b, PRIMARY KEY(b))", "table \"t\" has more than one primary key")]
    [DataRow("CREATE TABLE t(a TEXT PRIMARY KEY AUTOINCREMENT)", "AUTOINCREMENT is only allowed on an INTEGER PRIMARY KEY")]
    [DataRow("CREATE TABLE t(a INT PRIMARY KEY AUTOINCREMENT)", "AUTOINCREMENT is only allowed on an INTEGER PRIMARY KEY")]
    [DataRow("CREATE TABLE t(a DEFAULT (b))", "default value of column [a] is not constant")]
    [DataRow("CREATE TABLE t(a DEFAULT ((SELECT 1)))", "default value of column [a] is not constant")]
    [DataRow("CREATE TABLE t(a DEFAULT (?1))", "default value of column [a] is not constant")]
    [DataRow("CREATE TABLE t(a CHECK ((SELECT 1)))", "subqueries prohibited in CHECK constraints")]
    [DataRow("CREATE TABLE t(a CHECK (?1))", "parameters prohibited in CHECK constraints")]
    [DataRow("CREATE TABLE t(a CHECK (b > 0))", "no such column: b")]
    [DataRow("CREATE TABLE w(a, CHECK(x.a > 0))", "no such column: x.a")]
    [DataRow("CREATE TABLE t(a CHECK(count(*)))", "misuse of aggregate function count()")]
    [DataRow("CREATE TABLE t(a CHECK(nofunc(a)))", "no such function: nofunc")]
    [DataRow("CREATE TABLE t(a COLLATE foo)", "no such collation sequence: foo")]
    [DataRow("CREATE TABLE sqlite_x(a)", "object name reserved for internal use: sqlite_x")]
    [DataRow("CREATE TABLE nope.t(a)", "unknown database nope")]
    [DataRow("CREATE TEMP TABLE main.v(a)", "temporary table name must be unqualified")]
    [DataRow("CREATE TABLE t(a); CREATE INDEX i ON t(a); CREATE TABLE i(b)", "there is already an index named i")]
    [DataRow("CREATE TABLE u(a, PRIMARY KEY(nope))", "no such column: nope")]
    [DataRow("CREATE TABLE u(a, UNIQUE(nope))", "no such column: nope")]
    [DataRow("CREATE TABLE u(a, PRIMARY KEY(a+1))", "expressions prohibited in PRIMARY KEY and UNIQUE constraints")]
    [DataRow("CREATE TABLE u(a, UNIQUE(a COLLATE nocase, a+1))", "expressions prohibited in PRIMARY KEY and UNIQUE constraints")]
    [DataRow("CREATE TABLE u AS SELECT 1; CREATE TABLE u AS SELECT 1", "table u already exists")]
    [DataRow("CREATE TABLE t(a UNIQUE ON CONFLICT IGNORE, UNIQUE(a), UNIQUE(a) ON CONFLICT REPLACE)", "conflicting ON CONFLICT clauses specified")]
    public void Run_SchemaError_IsSqliteError(string sql, string expected)
    {
        string error = ErrorOf(sql);

        Assert.AreEqual(expected, error);
    }

    [TestMethod]
    [DataRow("CREATE TABLE t(a) WITHOUT ROWID", "WITHOUT ROWID tables are not supported yet")]
    [DataRow("CREATE TABLE t(a INT) STRICT", "STRICT tables are not supported yet")]
    [DataRow("CREATE TABLE t(a AS (1))", "generated columns are not supported yet")]
    public void Run_OutsideTheSubset_SaysSo(string sql, string expected)
    {
        string error = ErrorOf(sql);

        Assert.AreEqual(expected, error);
    }

    [TestMethod]
    [DataRow("CREATE TABLE t(a); CREATE TABLE IF NOT EXISTS t(b); SELECT 'ok'", "'ok'")]
    [DataRow("CREATE TABLE u AS SELECT 1; CREATE TABLE IF NOT EXISTS u AS SELECT 1; SELECT 'ok'", "'ok'")]
    [DataRow("CREATE TABLE t(a DEFAULT (random())); CREATE TABLE u(a, b, PRIMARY KEY(a, A)); SELECT 'ok'", "'ok'", DisplayName = "Observed: random() is a constant DEFAULT; a key may repeat a column")]
    [DataRow("CREATE TABLE t(a DEFAULT (true), b DEFAULT (-1)); INSERT INTO t DEFAULT VALUES; SELECT * FROM t", "1,-1")]
    [DataRow("CREATE TABLE u3(a CHECK(rowid > 0)); INSERT INTO u3 VALUES(1); SELECT * FROM u3", "1", DisplayName = "Observed: a CHECK may read the rowid")]
    [DataRow("CREATE TABLE v(a, CHECK(v.a > 0), CHECK(main.v.a > 0)); INSERT INTO v VALUES(0)", "error: CHECK constraint failed: v.a > 0")]
    [DataRow("CREATE TABLE t(a REFERENCES p(x), b, FOREIGN KEY(b) REFERENCES p); INSERT INTO t VALUES(1, 2); SELECT * FROM t", "1,2", DisplayName = "foreignkeys.html 2: not enforced")]
    [DataRow("CREATE TEMP TABLE t(a); CREATE TABLE t(b); INSERT INTO t VALUES(1); SELECT 'temp', * FROM temp.t; SELECT 'main', * FROM main.t", "'temp',1", DisplayName = "Observed: a TEMP table hides a main one")]
    [DataRow("CREATE TABLE t(a UNIQUE ON CONFLICT IGNORE, UNIQUE(a)); INSERT INTO t VALUES(1),(1); SELECT * FROM t", "1", DisplayName = "Observed: constraints that share an index share its ON CONFLICT")]
    [DataRow("CREATE TABLE t(a UNIQUE, UNIQUE(a) ON CONFLICT IGNORE); INSERT INTO t VALUES(1),(1); SELECT * FROM t", "1")]
    [DataRow("CREATE TABLE t(a UNIQUE ON CONFLICT IGNORE, UNIQUE(a) ON CONFLICT IGNORE); INSERT INTO t VALUES(1),(1); SELECT * FROM t", "1")]
    [DataRow("CREATE TABLE temp.u(a); INSERT INTO temp.u VALUES(1); SELECT * FROM u", "1")]
    public void Run_Table_IsCreated(string sql, string expected)
    {
        string transcript = Run(sql);

        Assert.AreEqual(expected, transcript);
    }

    /// <summary>A tree built without text has no table constraints' text to list (ADR-0173).</summary>
    [TestMethod]
    public void Run_TableConstraintsWithoutText_AreRefused()
    {
        SqlStatementExecutor database = NewDatabase();
        SqlCreateTableStatement create = (SqlCreateTableStatement)Parse("CREATE TABLE t(a, UNIQUE(a))")[0] with { Definition = null };

        SqlException error = Assert.ThrowsExactly<SqlException>(() => database.Execute(create));

        Assert.AreEqual("table constraints without their CREATE TABLE text are not supported yet", error.Message);
        Assert.IsEmpty(database.Catalogue.MainObjects);
    }

    /// <summary>
    /// datatype3 3.1 for the types agate-sql writes (observed: <c>typeof</c> gives text, real, text, integer, text, integer, integer):
    /// <c>INSERT INTO ty VALUES(1, '1.50', '2020-01-01', '5', 'true', 1.0, '3')</c>.
    /// </summary>
    [TestMethod]
    public void Run_DeclaredTypes_GiveTheirAffinities()
    {
        string transcript = Run(
            "CREATE TABLE ty(a VARCHAR(10), b DECIMAL(5,2), c DATE, d TIMESTAMP, e BOOLEAN, f TIME, g \"INTEGER\");"
            + "INSERT INTO ty VALUES(1, '1.50', '2020-01-01', '5', 'true', 1.0, '3');"
            + "SELECT * FROM ty");

        Assert.AreEqual("'1',1.5,'2020-01-01',5,'true',1,3", transcript);
    }

    /// <summary>lang_createtable 2, observed: names made unique, types from each expression's affinity, rows in order.</summary>
    [TestMethod]
    public void Run_AsSelect_TakesTheResultsColumnsAndRows()
    {
        SqlStatementExecutor database = NewDatabase();
        Run(database, "CREATE TABLE t(a INTEGER, b TEXT, c REAL, d, e NUMERIC); INSERT INTO t VALUES(1,'x',1.5,NULL,2);"
            + "CREATE TABLE u AS SELECT a, b, c, d, e, a+1, 'lit', a AS a FROM t");

        SqlTable table = database.Catalogue.FindTable(new Sql.Ast.SqlQualifiedName(null, "u"))!;
        string columns = string.Join(", ", table.Columns.Select(column => $"{column.Name} {column.DeclaredType}".TrimEnd()));
        Assert.AreEqual("a INT, b TEXT, c REAL, d, e NUM, a+1, 'lit', a:1 INT", columns);
        Assert.AreEqual("1,1,'x',1.5,NULL,2,2,'lit',1", Dump(database, "u"));
    }

    [TestMethod]
    [DataRow(SqlAffinity.Integer, "INT")]
    [DataRow(SqlAffinity.Real, "REAL")]
    [DataRow(SqlAffinity.Numeric, "NUM")]
    [DataRow(SqlAffinity.Text, "TEXT")]
    [DataRow(SqlAffinity.Blob, "")]
    [DataRow(SqlAffinity.None, "")]
    public void DeclaredTypeOf_Affinity_IsCreateTableAsType(SqlAffinity affinity, string expected)
    {
        string type = SqlCreateTableRun.DeclaredTypeOf(affinity);

        Assert.AreEqual(expected, type);
    }
}
