using System.Globalization;
using Snip.Csvkit.Sql.Execution.Statements;
using Snip.Csvkit.Sql.Session;
using Snip.Csvkit.Sql.Storage;
using static Snip.Csvkit.Sql.UnitTests.Session.SessionQueries;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>
/// The catalogue's list of tables and indexes, as <c>sqlite_schema</c> shows it (<c>schematab.html</c>,
/// <c>fileformat2.html</c> section 2.6, SQLite 3.50.4). Every expected line was observed from the sqlite3 3.50.4 shell:
/// <c>type|name|tbl_name|sql</c>, a NULL written <c>NULL</c>.
/// </summary>
[TestClass]
public sealed class SqlCatalogueTests
{
    [TestMethod]
    [DataRow("CREATE TABLE  t ( a , b ) ;", "table|t|t|CREATE TABLE t ( a , b )")]
    [DataRow("create table if not exists main . 'q q' (a) /* c */ ;", "table|q q|q q|CREATE TABLE 'q q' (a)", DisplayName = "IF NOT EXISTS, the schema and a comment go")]
    [DataRow("CREATE TABLE/**/t/*x*/(a)  ", "table|t|t|CREATE TABLE t/*x*/(a)")]
    [DataRow("\nCREATE TABLE t (\n\ta DECIMAL, \n\tb VARCHAR\n)\n\n", "table|t|t|CREATE TABLE t (\n\ta DECIMAL, \n\tb VARCHAR\n)", DisplayName = "SQLAlchemy's layout stays")]
    [DataRow("CREATE TABLE t AS SELECT 1 AS a, 'x' AS \"b c\", CAST(1 AS INT) AS i, 1+1", "table|t|t|CREATE TABLE t(a,\"b c\",i INT,\"1+1\")")]
    [DataRow("CREATE TABLE IF NOT EXISTS t AS SELECT 1 a, 1 b, 1 c, 1 d, 1 e, 1 f", "table|t|t|CREATE TABLE t(\n  a,\n  b,\n  c,\n  d,\n  e,\n  f\n)")]
    public void MainObjects_CreateTable_KeepsSqlitesText(string sql, string expected)
    {
        SqlSession session = NewSession(sql);

        string listed = Listed(session.Catalogue.MainObjects);

        Assert.AreEqual(expected, listed);
    }

    [TestMethod]
    [DataRow("CREATE unique INDEX if not exists main.i on t ( a ) where a > 1 -- x\n ;", "CREATE UNIQUE INDEX i on t ( a ) where a > 1 -- x\n ", DisplayName = "Everything before the semicolon stays")]
    [DataRow("create index i on t(b)", "CREATE INDEX i on t(b)")]
    [DataRow("CREATE INDEX /*y*/ i ON T(a) ", "CREATE INDEX i ON T(a) ")]
    public void MainObjects_CreateIndex_KeepsSqlitesText(string sql, string expected)
    {
        SqlSession session = NewSession("CREATE TABLE t(a, b)", sql);

        SqlSchemaObject index = session.Catalogue.MainObjects[1];

        Assert.AreEqual("index", index.Type);
        Assert.AreEqual("i", index.Name);
        Assert.AreEqual("t", index.TableName);
        Assert.AreEqual(expected, index.Sql);
    }

    [TestMethod]
    [DataRow(
        "CREATE TABLE t(a UNIQUE, b PRIMARY KEY, c INTEGER, UNIQUE(a), UNIQUE(a,b), UNIQUE(b,a), UNIQUE(a COLLATE NOCASE), UNIQUE (c DESC), UNIQUE(c), unique(A))",
        6,
        DisplayName = "One index for the same columns and collations")]
    [DataRow("CREATE TABLE t(a INTEGER PRIMARY KEY, UNIQUE(a))", 1)]
    [DataRow("CREATE TABLE t(a INTEGER PRIMARY KEY DESC)", 1)]
    [DataRow("CREATE TABLE t(a INTEGER, UNIQUE(a), PRIMARY KEY(a))", 1)]
    [DataRow("CREATE TABLE t(a UNIQUE, UNIQUE(a, a), UNIQUE(a,a))", 2)]
    [DataRow("CREATE TABLE t(a INTEGER PRIMARY KEY)", 0)]
    public void MainObjects_Constraints_ListAnAutomaticIndexEach(string sql, int indexes)
    {
        SqlSession session = NewSession(sql);

        string listed = Listed(session.Catalogue.MainObjects.Skip(1));

        string expected = string.Join("\n", Enumerable.Range(1, indexes).Select(number => string.Create(CultureInfo.InvariantCulture, $"index|sqlite_autoindex_t_{number}|t|NULL")));
        Assert.AreEqual(expected, listed);
    }

    [TestMethod]
    public void TempObjects_TempTableAndItsIndexes_AreListedApart()
    {
        SqlSession session = NewSession(
            "CREATE TEMP TABLE IF NOT EXISTS  t(a UNIQUE)",
            "CREATE INDEX temp.i ON t(a)",
            "CREATE TABLE s(a)",
            "CREATE INDEX i2 ON t(a)",
            "CREATE TEMPORARY TABLE v AS SELECT 1 AS x");

        string main = Listed(session.Catalogue.MainObjects);
        string temp = Listed(session.Catalogue.TempObjects);

        Assert.AreEqual("table|s|s|CREATE TABLE s(a)", main);
        Assert.AreEqual(
            "table|t|t|CREATE TABLE t(a UNIQUE)\nindex|sqlite_autoindex_t_1|t|NULL\nindex|i|t|CREATE INDEX i ON t(a)\nindex|i2|t|CREATE INDEX i2 ON t(a)\ntable|v|v|CREATE TABLE v(x)",
            temp);
    }

    [TestMethod]
    public void MainObjects_Autoincrement_ListsTheSequenceAfterTheTablesIndexes()
    {
        SqlSession session = NewSession("CREATE TABLE t(a INTEGER PRIMARY KEY AUTOINCREMENT, b UNIQUE)", "CREATE TABLE y(a)", "DROP TABLE t");

        string listed = Listed(session.Catalogue.MainObjects);

        Assert.AreEqual("table|sqlite_sequence|sqlite_sequence|CREATE TABLE sqlite_sequence(name,seq)\ntable|y|y|CREATE TABLE y(a)", listed);
    }

    [TestMethod]
    public void MainObjects_DropAndCreateAgain_ListsTheNewOneLast()
    {
        SqlSession session = NewSession("CREATE TABLE x(a)", "CREATE TABLE y(a)", "CREATE INDEX xi ON x(a)", "CREATE INDEX yi ON y(a)", "DROP TABLE X", "DROP INDEX YI", "CREATE TABLE x(c)");

        string listed = Listed(session.Catalogue.MainObjects);

        Assert.AreEqual("table|y|y|CREATE TABLE y(a)\ntable|x|x|CREATE TABLE x(c)", listed);
    }

    [TestMethod]
    [DataRow("BEGIN", "ROLLBACK")]
    [DataRow("SAVEPOINT s", "ROLLBACK TO s")]
    public void MainObjects_RolledBack_ListsWhatWasThereInItsPlace(string begin, string rollback)
    {
        SqlSession session = NewSession("CREATE TABLE x(a UNIQUE)", "CREATE INDEX i ON x(a)", "CREATE TABLE y(a)");
        string before = Listed(session.Catalogue.MainObjects);

        foreach (string sql in new[] { begin, "DROP INDEX i", "DROP TABLE x", "CREATE TABLE q(a UNIQUE)", "CREATE TABLE x(z)", rollback })
        {
            session.Execute(sql);
        }

        Assert.AreEqual("table|x|x|CREATE TABLE x(a UNIQUE)\nindex|sqlite_autoindex_x_1|x|NULL\nindex|i|x|CREATE INDEX i ON x(a)\ntable|y|y|CREATE TABLE y(a)", before);
        Assert.AreEqual(before, Listed(session.Catalogue.MainObjects));
    }

    [TestMethod]
    public void MainObjects_Table_GivesItsRowsByRowId()
    {
        SqlSession session = NewSession("CREATE TABLE t(a TEXT, b REAL)", "INSERT INTO t(rowid, a, b) VALUES (9, 1, 2), (-4, NULL, 'x'), (3, x'00', 1.5)");

        SqlSchemaTable table = (SqlSchemaTable)session.Catalogue.MainObjects[0];

        Assert.AreEqual("-4:NULL,x 3:X'00',1.5 9:1,2.0", string.Join(' ', table.Rows.Select(row => Written(row.RowId, row.Values))));
        CollectionAssert.AreEqual(new[] { "a", "b" }, table.Columns.Select(column => column.Name).ToArray());
        CollectionAssert.AreEqual(new[] { SqlAffinity.Text, SqlAffinity.Real }, table.Columns.Select(column => column.Affinity).ToArray());
        Assert.IsNull(table.RowIdColumn);
        Assert.IsNull(table.KeyTerms);
    }

    [TestMethod]
    public void MainObjects_IntegerPrimaryKey_IsTheRowIdColumn()
    {
        SqlSession session = NewSession("CREATE TABLE t(a, id INTEGER PRIMARY KEY)", "INSERT INTO t VALUES ('x', 7)");

        SqlSchemaTable table = (SqlSchemaTable)session.Catalogue.MainObjects[0];

        Assert.AreEqual(1, table.RowIdColumn);
        Assert.AreEqual("7:x,7", Written(table.Rows[0].RowId, table.Rows[0].Values));
    }

    /// <summary>Observed by scanning each index with <c>INDEXED BY</c>.</summary>
    [TestMethod]
    [DataRow("CREATE TABLE t(a, b, UNIQUE(a DESC, b))", null, "INSERT INTO t VALUES(1,2),(3,4),(1,1),(NULL,5),(NULL,1)", "2:3,4 3:1,1 1:1,2 5:NULL,1 4:NULL,5")]
    [DataRow("CREATE TABLE t(a PRIMARY KEY DESC)", null, "INSERT INTO t VALUES(1),(3),(2)", "2:3 3:2 1:1")]
    [DataRow("CREATE TABLE t(a UNIQUE, UNIQUE(a DESC))", null, "INSERT INTO t VALUES(1),(3),(2)", "1:1 3:2 2:3", DisplayName = "The first constraint's direction holds")]
    [DataRow("CREATE TABLE t(a INTEGER PRIMARY KEY, b COLLATE NOCASE)", "CREATE INDEX i ON t(b, a DESC)", "INSERT INTO t VALUES(1,'B'),(2,'a'),(3,'b'),(4,NULL),(5,2)", "4:NULL,4 5:2,5 2:a,2 3:b,3 1:B,1")]
    [DataRow("CREATE TABLE t(a INTEGER PRIMARY KEY, b COLLATE NOCASE)", "CREATE INDEX i ON t(b DESC) WHERE b > 'a'", "INSERT INTO t VALUES(1,'B'),(2,'a'),(3,'b'),(4,NULL),(5,2)", "1:B 3:b", DisplayName = "Equal keys go by rowid, and a partial index leaves rows out")]
    [DataRow("CREATE TABLE t(a INTEGER PRIMARY KEY, b COLLATE NOCASE)", "CREATE INDEX i ON t(b||'x')", "INSERT INTO t VALUES(1,'B'),(2,'a'),(3,'b'),(5,2)", "5:2x 1:Bx 2:ax 3:bx")]
    public void MainObjects_Index_GivesItsEntriesInOrder(string createTable, string? createIndex, string insert, string expected)
    {
        SqlSession session = NewSession(createTable, createIndex ?? string.Empty, insert);

        SqlSchemaIndex index = (SqlSchemaIndex)session.Catalogue.MainObjects[1];

        Assert.AreEqual(expected, string.Join(' ', index.Entries.Select(entry => Written(entry.Values[^1].Integer, [.. entry.Values.SkipLast(1)]))));
    }

    [TestMethod]
    public void MainObjects_Index_GivesWhatOrdersItsTermsAndRowIds()
    {
        SqlSession session = NewSession("CREATE TABLE t(a COLLATE NOCASE, b)", "CREATE INDEX i ON t(a DESC, b, (b||'x') COLLATE RTRIM)");

        SqlSchemaIndex index = (SqlSchemaIndex)session.Catalogue.MainObjects[1];

        CollectionAssert.AreEqual(
            new SqlIndexTerm[] { new(SqlCollations.NoCase, true), new(SqlCollations.Binary, false), new(SqlCollations.Rtrim, false), new(SqlCollations.Binary, false) },
            index.Terms.ToArray());
    }

    [TestMethod]
    [DataRow(1, 1, 0)]
    [DataRow(1, 2, 1)]
    [DataRow(2, 1, -1)]
    public void Compare_KeysUnderADescendingTerm_AreBackwards(long left, long right, int expected)
    {
        SqlIndexTerm[] terms = [new(SqlCollations.Binary, false), new(SqlCollations.Binary, true)];

        int order = SqlIndexTerm.Compare(terms, [SqlValue.Null, SqlValue.FromInteger(left)], [SqlValue.Null, SqlValue.FromInteger(right)]);

        Assert.AreEqual(expected, Math.Sign(order));
    }

    /// <summary>fileformat2.html 2.4 and 2.5.1: the key's columns begin a row's record, and end an index's.</summary>
    [TestMethod]
    public void MainObjects_WithoutRowIdTable_GivesRowsAndEntriesByItsKey()
    {
        SqlSession session = NewSession(
            "CREATE TABLE t(a, v AS (a), b COLLATE NOCASE, c UNIQUE, PRIMARY KEY(b DESC, a)) WITHOUT ROWID",
            "CREATE INDEX i ON t(a)",
            "INSERT INTO t VALUES (1, 'x', 7), (2, 'y', NULL), (3, 'y', NULL)");

        SqlSchemaTable table = (SqlSchemaTable)session.Catalogue.MainObjects[0];
        SqlSchemaIndex unique = (SqlSchemaIndex)session.Catalogue.MainObjects[1];
        SqlSchemaIndex created = (SqlSchemaIndex)session.Catalogue.MainObjects[2];

        Assert.HasCount(3, session.Catalogue.MainObjects);
        Assert.IsNull(table.RowIdColumn);
        Assert.AreEqual("0:y,2,NULL 0:y,3,NULL 0:x,1,7", string.Join(' ', table.Rows.Select(row => Written(row.RowId, row.Values))));
        CollectionAssert.AreEqual(new SqlIndexTerm[] { new(SqlCollations.NoCase, true), new(SqlCollations.Binary, false) }, table.KeyTerms!.ToArray());
        CollectionAssert.AreEqual(
            new SqlIndexTerm[] { new(SqlCollations.Binary, false), new(SqlCollations.NoCase, false), new(SqlCollations.Binary, false) },
            unique.Terms.ToArray(),
            "A constraint's index has the key's DESC term forwards.");
        Assert.AreEqual("0:NULL,y,2 0:NULL,y,3 0:7,x,1", string.Join(' ', unique.Entries.Select(entry => Written(0, entry.Values))));
        CollectionAssert.AreEqual(new SqlIndexTerm[] { new(SqlCollations.Binary, false), new(SqlCollations.NoCase, true) }, created.Terms.ToArray());
        Assert.AreEqual("0:1,x 0:2,y 0:3,y", string.Join(' ', created.Entries.Select(entry => Written(0, entry.Values))));
    }

    private static string Listed(IEnumerable<SqlSchemaObject> objects) =>
        string.Join("\n", objects.Select(schemaObject => $"{schemaObject.Type}|{schemaObject.Name}|{schemaObject.TableName}|{schemaObject.Sql ?? "NULL"}"));

    private static string Written(long rowId, IReadOnlyList<SqlValue> values) =>
        string.Create(CultureInfo.InvariantCulture, $"{rowId}:{string.Join(',', values.Select(Shown))}");

    private static string Shown(SqlValue value) => value.StorageClass switch
    {
        SqlStorageClass.Null => "NULL",
        SqlStorageClass.Blob => $"X'{Convert.ToHexString(value.Blob.Span)}'",
        _ => SqlAffinityConversion.ToText(value).Text,
    };
}
