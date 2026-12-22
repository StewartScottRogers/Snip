using Snip.Csvkit.Sql.UnitTests.Session;
using static Snip.Csvkit.Sql.UnitTests.Execution.Statements.StatementScripts;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>
/// <c>sqlite_schema</c>, <c>sqlite_master</c> and their <c>temp</c> twins (<c>schematab.html</c>, SQLite 3.50.4). Rows and
/// messages were observed from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlSchemaTablesTests
{
    private const string Objects = "CREATE TABLE t(a UNIQUE); CREATE INDEX i ON t(a); CREATE TEMP TABLE tt(b); CREATE TABLE c AS SELECT 1; ";

    [TestMethod]
    [DataRow("sqlite_schema")]
    [DataRow("sqlite_master")]
    [DataRow("SQLITE_Master")]
    [DataRow("main.sqlite_schema")]
    [DataRow("MAIN.sqlite_master")]
    public void Select_MainSchemaTable_ListsMainsObjects(string table)
    {
        string transcript = Run($"{Objects}SELECT type, name, tbl_name, sql FROM {table}");

        Assert.AreEqual(
            "'table','t','t','CREATE TABLE t(a UNIQUE)'\n'index','sqlite_autoindex_t_1','t',NULL\n'index','i','t','CREATE INDEX i ON t(a)'\n'table','c','c','CREATE TABLE c(\"1\")'",
            transcript);
    }

    [TestMethod]
    [DataRow("sqlite_temp_schema")]
    [DataRow("sqlite_temp_master")]
    [DataRow("temp.sqlite_temp_master")]
    [DataRow("temp.sqlite_schema")]
    [DataRow("TEMP.sqlite_master")]
    public void Select_TempSchemaTable_ListsTempsObjects(string table)
    {
        string transcript = Run($"{Objects}SELECT * FROM {table}");

        Assert.AreEqual("'table','tt','tt',2,'CREATE TABLE tt(b)'", transcript);
    }

    [TestMethod]
    [DataRow(Objects + "SELECT name, rootpage FROM sqlite_schema", "'t',2\n'sqlite_autoindex_t_1',3\n'i',4\n'c',5")]
    [DataRow("SELECT * FROM sqlite_schema", "", DisplayName = "An empty database")]
    [DataRow("CREATE TABLE t(a); SELECT name FROM sqlite_schema WHERE type = 'TABLE' OR name = 'T'", "", DisplayName = "Its columns compare as BINARY")]
    [DataRow("CREATE TABLE t(a); SELECT x.name FROM main.sqlite_master x", "'t'")]
    [DataRow("CREATE TABLE s AS SELECT * FROM sqlite_master; SELECT sql FROM sqlite_master", "'CREATE TABLE s(\n  type TEXT,\n  name TEXT,\n  tbl_name TEXT,\n  rootpage INT,\n  sql TEXT\n)'")]
    [DataRow("CREATE TABLE t(a); BEGIN; DROP TABLE t; ROLLBACK; SELECT name FROM sqlite_schema", "'t'")]
    public void Select_SchemaTable_ReadsAsATable(string sql, string expected)
    {
        string transcript = Run(sql);

        Assert.AreEqual(expected, transcript);
    }

    [TestMethod]
    public void Select_CommonTableOfTheSameName_HidesTheSchemaTable()
    {
        string rows = SessionQueries.RowsOf(SessionQueries.NewSession("CREATE TABLE t(a)"), "WITH sqlite_master AS (SELECT 7) SELECT * FROM sqlite_master");

        Assert.AreEqual("7", rows);
    }

    [TestMethod]
    [DataRow("SELECT * FROM main.sqlite_temp_master", "no such table: main.sqlite_temp_master")]
    [DataRow("SELECT * FROM nope.sqlite_master", "no such table: nope.sqlite_master")]
    [DataRow("INSERT INTO sqlite_master VALUES(1,2,3,4,5)", "table sqlite_master may not be modified")]
    [DataRow("UPDATE sqlite_schema SET sql=1", "table sqlite_master may not be modified")]
    [DataRow("DELETE FROM temp.sqlite_master", "table sqlite_temp_master may not be modified")]
    [DataRow("CREATE INDEX i ON sqlite_master(name)", "table sqlite_master may not be indexed")]
    [DataRow("CREATE INDEX i ON sqlite_temp_master(name)", "table sqlite_temp_master may not be indexed")]
    [DataRow("CREATE INDEX temp.i ON sqlite_master(name)", "cannot create a TEMP index on non-TEMP table \"sqlite_master\"")]
    [DataRow("CREATE TABLE t(id INTEGER PRIMARY KEY AUTOINCREMENT); CREATE INDEX i ON sqlite_sequence(name)", "table sqlite_sequence may not be indexed")]
    [DataRow("DROP TABLE main.sqlite_schema", "table sqlite_master may not be dropped")]
    [DataRow("DROP TABLE IF EXISTS temp.sqlite_schema", "table sqlite_temp_master may not be dropped")]
    [DataRow("DROP VIEW sqlite_master", "table sqlite_master may not be dropped")]
    public void Statement_OnSchemaTable_IsSqliteError(string sql, string expected)
    {
        string error = ErrorOf(sql);

        Assert.AreEqual(expected, error);
    }
}
