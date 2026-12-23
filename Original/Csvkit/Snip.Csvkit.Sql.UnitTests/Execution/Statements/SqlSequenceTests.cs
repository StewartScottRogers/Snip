using static Snip.Csvkit.Sql.UnitTests.Execution.Statements.StatementScripts;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>
/// AUTOINCREMENT and <c>sqlite_sequence</c>: sqlite.org <c>autoinc.html</c>, SQLite 3.50.4 documentation; rows observed
/// from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlSequenceTests
{
    [TestMethod]
    public void Note_Autoincrement_NeverReusesARowid()
    {
        string transcript = Run(
            "CREATE TABLE t(id INTEGER PRIMARY KEY AUTOINCREMENT, b); SELECT * FROM sqlite_sequence;"
            + "INSERT INTO t(b) VALUES('a'),('b'); DELETE FROM t WHERE id = 2; INSERT INTO t(b) VALUES('c'); INSERT INTO t VALUES(-5,'neg');"
            + "INSERT INTO t(b) VALUES('d'); SELECT * FROM t; SELECT * FROM sqlite_sequence;"
            + "UPDATE t SET id = 100 WHERE id = 1; SELECT * FROM sqlite_sequence; INSERT INTO t(b) VALUES('e'); SELECT * FROM t;"
            + "BEGIN; INSERT INTO t(b) VALUES('f'); ROLLBACK; SELECT * FROM sqlite_sequence;"
            + "CREATE TABLE \"Mixed\"(id INTEGER PRIMARY KEY AUTOINCREMENT); INSERT INTO mixed DEFAULT VALUES; SELECT * FROM sqlite_sequence");

        Assert.AreEqual(
            "-5,'neg'\n1,'a'\n3,'c'\n4,'d'\n't',4\n't',4\n-5,'neg'\n3,'c'\n4,'d'\n100,'a'\n101,'e'\n't',101\n't',101\n'Mixed',1",
            transcript);
    }

    [TestMethod]
    public void Note_ExplicitRowid_RaisesTheSequence()
    {
        string transcript = Run(
            "CREATE TABLE t(id INTEGER PRIMARY KEY AUTOINCREMENT, b); INSERT INTO t(b) VALUES('a'); INSERT INTO t VALUES(10,'b');"
            + "DELETE FROM t; INSERT INTO t(b) VALUES('c'); SELECT * FROM t; SELECT * FROM sqlite_sequence");

        Assert.AreEqual("11,'c'\n't',11", transcript);
    }

    [TestMethod]
    [DataRow("CREATE TABLE v(id INTEGER PRIMARY KEY AUTOINCREMENT, a); INSERT INTO v VALUES(9223372036854775807,'max'); INSERT INTO v(a) VALUES('after')", "database or disk is full")]
    [DataRow("SELECT * FROM sqlite_sequence", "no such table: sqlite_sequence", DisplayName = "Made with the first AUTOINCREMENT table")]
    public void Next_Autoincrement_IsSqliteError(string sql, string expected)
    {
        string error = ErrorOf(sql);

        Assert.AreEqual(expected, error);
    }

    [TestMethod]
    public void Read_SequenceRowChangedByUser_IsReadAsInteger()
    {
        string transcript = Run(
            "CREATE TABLE t(id INTEGER PRIMARY KEY AUTOINCREMENT); INSERT INTO t DEFAULT VALUES; UPDATE sqlite_sequence SET seq = 'x';"
            + "INSERT INTO t DEFAULT VALUES; CREATE TEMP TABLE u(id INTEGER PRIMARY KEY AUTOINCREMENT); INSERT INTO u DEFAULT VALUES;"
            + "SELECT * FROM t; SELECT * FROM temp.sqlite_sequence");

        Assert.AreEqual("1\n2\n'u',1", transcript);
    }

    /// <summary>Observed: a row that IGNORE skips, or that an upsert turns into an update, uses up its rowid all the same.</summary>
    [TestMethod]
    [DataRow("INSERT OR IGNORE INTO t(b) VALUES(1),(2),(1),(3)", "1,1\n3,2\n5,3\n't',5")]
    [DataRow("INSERT INTO t(b) VALUES(1) ON CONFLICT(b) DO UPDATE SET id=90", "90,1\n't',2")]
    public void Note_RowNotInserted_UsesUpItsRowid(string sql, string expected)
    {
        string transcript = Run($"CREATE TABLE t(id INTEGER PRIMARY KEY AUTOINCREMENT, b UNIQUE); INSERT INTO t VALUES(1, 1); {sql}; SELECT * FROM t; SELECT * FROM sqlite_sequence");

        Assert.AreEqual(expected, transcript);
    }

    [TestMethod]
    [DataRow("CREATE TABLE s(id INTEGER PRIMARY KEY AUTOINCREMENT); INSERT INTO sqlite_sequence VALUES(NULL, 5); INSERT INTO s DEFAULT VALUES; SELECT * FROM sqlite_sequence", "NULL,5\n's',1", DisplayName = "A row of another name is not the table's")]
    [DataRow("CREATE TABLE s2(id INTEGER PRIMARY KEY AUTOINCREMENT); DROP TABLE s2; SELECT 'dropped'", "'dropped'", DisplayName = "A table that never had a row has none to forget")]
    public void Sequence_OddRows_AreLeftAlone(string sql, string expected)
    {
        string transcript = Run(sql);

        Assert.AreEqual(expected, transcript);
    }
}
