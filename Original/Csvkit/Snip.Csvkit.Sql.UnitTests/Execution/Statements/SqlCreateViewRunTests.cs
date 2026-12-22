using static Snip.Csvkit.Sql.UnitTests.Execution.Statements.StatementScripts;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>
/// <c>CREATE VIEW</c> and <c>DROP VIEW</c>: sqlite.org <c>lang_createview.html</c> and <c>lang_dropview.html</c>, SQLite
/// 3.50.4 documentation. Every row was observed from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlCreateViewRunTests
{
    [TestMethod]
    [DataRow("CREATE VIEW v AS SELECT 1, 'x'; SELECT * FROM v", "1,'x'")]
    [DataRow("CREATE VIEW v AS SELECT a FROM t; CREATE TABLE t(a); INSERT INTO t VALUES(9); SELECT * FROM v", "9", DisplayName = "Its table may come later")]
    [DataRow("CREATE VIEW v(p, 'q r', \"s\") AS VALUES(1,2,3); SELECT s, \"q r\", v.p, main.v.p FROM v", "3,2,1,1", DisplayName = "Column list")]
    [DataRow("CREATE TEMP VIEW v AS SELECT 1; SELECT * FROM temp.v; SELECT type, name, tbl_name, rootpage, sql FROM sqlite_temp_schema", "1\n'view','v','v',0,'CREATE VIEW v AS SELECT 1'")]
    [DataRow("CREATE TEMPORARY VIEW temp.v AS SELECT 1; SELECT * FROM v", "1")]
    [DataRow("CREATE VIEW temp.v AS SELECT 1; SELECT count(*) FROM sqlite_temp_schema", "1")]
    [DataRow("CREATE VIEW IF NOT EXISTS v AS SELECT 1; CREATE VIEW IF NOT EXISTS V AS SELECT 2; SELECT * FROM v", "1")]
    [DataRow("CREATE TABLE v(a); CREATE VIEW IF NOT EXISTS v AS SELECT 2; SELECT type FROM sqlite_schema", "'table'")]
    [DataRow("CREATE VIEW v AS SELECT 1; CREATE TABLE IF NOT EXISTS v(a); SELECT type FROM sqlite_schema", "'view'")]
    [DataRow("CREATE VIEW v AS SELECT 1; CREATE VIEW IF NOT EXISTS v AS SELECT 1 FROM temp.x; SELECT 'ok'", "'ok'")]
    [DataRow("CREATE VIEW v AS SELECT 1 FROM \"main\".t, MAIN.u; SELECT 'ok'", "'ok'")]
    [DataRow("CREATE TEMP VIEW v AS SELECT 1 FROM x.y; SELECT 'ok'", "'ok'")]
    [DataRow("CREATE VIEW v AS SELECT 1; CREATE TEMP VIEW v AS SELECT 2; SELECT * FROM v; DROP VIEW v; SELECT * FROM v", "2\n1")]
    [DataRow("CREATE VIEW \"a b\" AS SELECT 1; SELECT * FROM \"A B\"; DROP VIEW \"a b\"; SELECT count(*) FROM sqlite_schema", "1\n0")]
    [DataRow("CREATE VIEW v AS SELECT 1; CREATE TEMP TABLE v(a); DROP VIEW main.v; SELECT count(*) FROM sqlite_schema", "0")]
    [DataRow("CREATE TEMP VIEW v AS SELECT 1; CREATE TABLE v(a); DROP TABLE main.v; SELECT count(*) FROM sqlite_schema", "0")]
    [DataRow("CREATE VIEW v AS SELECT 1; BEGIN; DROP VIEW v; CREATE VIEW v AS SELECT 2; ROLLBACK; SELECT * FROM v", "1")]
    [DataRow("BEGIN; CREATE VIEW v AS SELECT 1; ROLLBACK; SELECT * FROM v", "error: no such table: v")]
    [DataRow("SAVEPOINT s; CREATE VIEW v AS SELECT 1; ROLLBACK TO s; RELEASE s; SELECT * FROM v", "error: no such table: v")]
    [DataRow("CREATE VIEW v AS SELECT 1; CREATE TABLE t(a); CREATE VIEW w AS SELECT 1; CREATE TABLE u(a); SELECT name, rootpage FROM sqlite_schema", "'v',0\n't',2\n'w',0\n'u',3")]
    [DataRow("CREATE VIEW v AS SELECT temp.u.a FROM u; SELECT 'ok'", "'ok'", DisplayName = "A column's schema is not checked")]
    public void Run_CreateOrDropView_KeepsTheView(string sql, string expected)
    {
        string transcript = Run(NewDatabaseWithEveryStage(), sql);

        Assert.AreEqual(expected, transcript);
    }

    /// <summary>schematab.html: without TEMP, IF NOT EXISTS and the schema; comments at the end stay and white space does not.</summary>
    [TestMethod]
    [DataRow("create  view /*c*/ main.V /*k*/ (a, \"b c\")  as  select A , b from t  /*z*/  ; ", "CREATE VIEW V /*k*/ (a, \"b c\")  as  select A , b from t  /*z*/")]
    [DataRow("create view if not exists v as select 1  \t\r\n ;", "CREATE VIEW v as select 1")]
    [DataRow("create view 'v' as select 1", "CREATE VIEW 'v' as select 1")]
    public void Run_CreateView_KeepsSqlitesText(string sql, string expected)
    {
        Execution(sql, out string kept);

        Assert.AreEqual(expected, kept);
    }

    [TestMethod]
    [DataRow("CREATE VIEW v AS SELECT 1; CREATE VIEW V AS SELECT 2", "view V already exists")]
    [DataRow("CREATE TABLE v(a); CREATE VIEW v AS SELECT 2", "table v already exists")]
    [DataRow("CREATE VIEW v AS SELECT 1; CREATE TABLE V(a)", "view V already exists")]
    [DataRow("CREATE VIEW v AS SELECT 1; CREATE TABLE V AS SELECT 3", "view V already exists")]
    [DataRow("CREATE TEMP VIEW v AS SELECT 1; CREATE TEMP TABLE v(a)", "view v already exists")]
    [DataRow("CREATE TABLE t(a); CREATE INDEX v ON t(a); CREATE VIEW v AS SELECT 1", "there is already an index named v")]
    [DataRow("CREATE TABLE t(a); CREATE VIEW v AS SELECT 1; CREATE INDEX v ON t(a)", "there is already a table named v")]
    [DataRow("CREATE VIEW sqlite_v AS SELECT 1 FROM temp.x", "object name reserved for internal use: sqlite_v")]
    [DataRow("CREATE VIEW x.v AS SELECT 1", "unknown database x")]
    [DataRow("CREATE TEMP VIEW main.v AS SELECT 1", "temporary table name must be unqualified")]
    [DataRow("DROP VIEW main.v", "no such view: main.v")]
    [DataRow("CREATE VIEW v AS SELECT 1; DROP TABLE v", "use DROP VIEW to delete view v")]
    [DataRow("CREATE VIEW v AS SELECT 1; DROP TABLE IF EXISTS V", "use DROP VIEW to delete view v")]
    [DataRow("CREATE VIEW v AS SELECT 1; DROP INDEX v", "no such index: v")]
    [DataRow("CREATE VIEW v AS SELECT 1; CREATE TEMP TABLE v(a); DROP VIEW v", "use DROP TABLE to delete table v")]
    [DataRow("CREATE TEMP VIEW v AS SELECT 1; DROP VIEW main.v", "no such view: main.v")]
    [DataRow("CREATE VIEW v AS SELECT 1; DROP VIEW v; SELECT * FROM v", "no such table: v")]
    [DataRow("CREATE VIEW v AS SELECT 1 a; CREATE INDEX i ON v(nope)", "views may not be indexed")]
    [DataRow("CREATE VIEW v AS SELECT 1 a; CREATE INDEX sqlite_i ON v(a)", "views may not be indexed")]
    [DataRow("CREATE VIEW v AS SELECT 1 a; CREATE INDEX temp.i ON v(a)", "cannot create a TEMP index on non-TEMP table \"v\"")]
    [DataRow("CREATE TEMP VIEW v AS SELECT 1 a; CREATE INDEX main.i ON v(a)", "no such table: main.v")]
    public void Run_NameTakenOrMissing_IsSqliteError(string sql, string expected)
    {
        string error = ErrorOf(sql);

        Assert.AreEqual(expected, error);
    }

    /// <summary>A view outside temp may name no other schema, wherever in its SELECT the name stands.</summary>
    [TestMethod]
    [DataRow("SELECT * FROM temp.x", "temp")]
    [DataRow("SELECT * FROM other.x", "other")]
    [DataRow("SELECT 1 UNION SELECT 1 FROM Temp.x", "Temp")]
    [DataRow("SELECT 1 FROM t JOIN u ON (SELECT 1 FROM temp.x)", "temp")]
    [DataRow("SELECT 1 FROM (t JOIN temp.x)", "temp")]
    [DataRow("SELECT 1 FROM (SELECT 1 FROM temp.x)", "temp")]
    [DataRow("SELECT 1 FROM temp.f(1)", "temp")]
    [DataRow("SELECT 1 FROM f((SELECT 1 FROM temp.x))", "temp")]
    [DataRow("SELECT (SELECT 1 FROM temp.x)", "temp")]
    [DataRow("SELECT max(1, 1 IN temp.x)", "temp")]
    [DataRow("SELECT count(*) FILTER (WHERE 1 IN temp.x) FROM t", "temp")]
    [DataRow("SELECT 1 WHERE 1 IN (SELECT 1 FROM temp.x)", "temp")]
    [DataRow("SELECT 1 WHERE 1 IN temp.f(1)", "temp")]
    [DataRow("SELECT 1 a GROUP BY (SELECT 1 FROM temp.x)", "temp")]
    [DataRow("SELECT 1 a GROUP BY 1 HAVING (SELECT 1 FROM temp.x)", "temp")]
    [DataRow("SELECT 1 ORDER BY (SELECT 1 FROM temp.x)", "temp")]
    [DataRow("SELECT 1 LIMIT (SELECT 1 FROM temp.x)", "temp")]
    [DataRow("VALUES((SELECT 1 FROM temp.x))", "temp")]
    [DataRow("WITH q AS (SELECT 1 FROM temp.x) SELECT 1", "temp", DisplayName = "Even in a common table expression nothing reads")]
    public void Run_ViewNamingAnotherSchema_IsRefused(string select, string schema)
    {
        string error = ErrorOf("CREATE VIEW v AS " + select);

        Assert.AreEqual($"view v cannot reference objects in database {schema}", error);
    }

    private static void Execution(string sql, out string kept)
    {
        Sql.Execution.Statements.SqlStatementExecutor database = NewDatabase();
        Run(database, sql);
        kept = database.Catalogue.MainObjects.Single().Sql!;
    }
}
