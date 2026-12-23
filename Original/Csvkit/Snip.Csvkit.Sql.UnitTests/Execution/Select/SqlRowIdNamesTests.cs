using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Parsing.Select;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Select;

/// <summary>
/// The rowid's three names (<c>lang_createtable.html</c> 3.5, SQLite 3.50.4), and where a select core writes one: a scan
/// carries rowids only then.
/// </summary>
[TestClass]
public sealed class SqlRowIdNamesTests
{
    [TestMethod]
    [DataRow("rowid", true)]
    [DataRow("OID", true)]
    [DataRow("_RowId_", true)]
    [DataRow("id", false)]
    [DataRow("row_id", false)]
    [DataRow("rowıd", false, DisplayName = "Only ASCII letters ignore case")]
    public void Has_Name_IsOneOfThree(string name, bool expected)
    {
        bool isRowIdName = SqlRowIdNames.Has(name);

        Assert.AreEqual(expected, isRowIdName);
    }

    [TestMethod]
    [DataRow("SELECT 1, a+(b*rowid) FROM t")]
    [DataRow("SELECT t.oid FROM t")]
    [DataRow("SELECT * FROM t WHERE rowid")]
    [DataRow("SELECT * FROM t GROUP BY rowid")]
    [DataRow("SELECT * FROM t HAVING rowid")]
    [DataRow("SELECT * FROM t ORDER BY rowid")]
    [DataRow("SELECT *, rowid FROM t")]
    [DataRow("SELECT * FROM (SELECT rowid)")]
    [DataRow("SELECT a FROM t WHERE b AND rowid = 1")]
    [DataRow("SELECT a FROM t GROUP BY b, rowid")]
    [DataRow("SELECT a FROM t GROUP BY a HAVING rowid")]
    [DataRow("SELECT a FROM t ORDER BY a, rowid")]
    [DataRow("SELECT a FROM t JOIN u ON a = oid")]
    [DataRow("SELECT a FROM (t JOIN u ON oid) JOIN v")]
    [DataRow("SELECT a FROM (SELECT rowid FROM u)")]
    [DataRow("SELECT count(*) FILTER (WHERE rowid) FROM t")]
    [DataRow("SELECT group_concat(a ORDER BY rowid) FROM t")]
    [DataRow("SELECT (SELECT t.rowid) FROM t")]
    [DataRow("SELECT a FROM t WHERE EXISTS (SELECT 1 FROM u WHERE oid)")]
    [DataRow("SELECT a FROM t WHERE a IN (SELECT 1 UNION SELECT rowid)")]
    [DataRow("SELECT (VALUES(1),(rowid)) FROM t")]
    [DataRow("SELECT (WITH c AS (SELECT rowid) SELECT 1 FROM c) FROM t")]
    [DataRow("SELECT (SELECT 1 FROM u ORDER BY rowid) FROM t")]
    [DataRow("SELECT (SELECT 1 FROM u LIMIT rowid) FROM t")]
    [DataRow("SELECT (SELECT 1 FROM u LIMIT 1 OFFSET rowid) FROM t")]
    public void AreWrittenIn_NameAnywhere_IsTrue(string sql)
    {
        bool areWritten = AreWrittenIn(sql);

        Assert.IsTrue(areWritten);
    }

    [TestMethod]
    [DataRow("SELECT * FROM t")]
    [DataRow("SELECT t.*, a, 'rowid', rowid(a) FROM t AS rowid WHERE b ORDER BY a")]
    [DataRow("SELECT a AS rowid FROM t JOIN rowid USING(oid)")]
    [DataRow("SELECT (SELECT 1 FROM u ORDER BY a LIMIT 1) FROM t")]
    public void AreWrittenIn_NoSuchColumnName_IsFalse(string sql)
    {
        bool areWritten = AreWrittenIn(sql);

        Assert.IsFalse(areWritten);
    }

    private static bool AreWrittenIn(string sql)
    {
        SqlSelectStatement select = SqlSelectParser.Parse(sql);
        return SqlRowIdNames.AreWrittenIn((SqlSelectCore)select.Body, select.OrderBy);
    }
}
