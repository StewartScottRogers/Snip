using static Snip.Csvkit.Sql.UnitTests.Execution.Select.SelectQueries;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Select;

/// <summary>
/// SELECT DISTINCT: sqlite.org <c>lang_select.html</c> section 2.5 (NULLs are not distinct), SQLite 3.50.4
/// documentation; the collation each column uses and which row of equals is kept were observed from the sqlite3 3.50.4
/// shell.
/// </summary>
[TestClass]
public sealed class SqlDistinctRowsTests
{
    [TestMethod]
    [DataRow("SELECT DISTINCT s FROM n", "'s'\n'b'\n'A'\nNULL", DisplayName = "The column's NOCASE; the first of equals")]
    [DataRow("SELECT DISTINCT s COLLATE binary FROM n", "'s COLLATE binary'\n'b'\n'A'\n'a'\n'B'\nNULL", DisplayName = "The expression's COLLATE")]
    [DataRow("SELECT DISTINCT s || '' FROM n", "'s || '''''\n'b'\n'A'\n'a'\n'B'\nNULL", DisplayName = "An expression's BINARY")]
    [DataRow("SELECT DISTINCT column1 FROM (VALUES (1),(1.0),('1'),(NULL),(NULL))", "'column1'\n1\n'1'\nNULL", DisplayName = "1 is 1.0 but not '1'; NULLs are one")]
    [DataRow("SELECT DISTINCT 1 FROM t", "'1'\n1")]
    [DataRow("SELECT DISTINCT b FROM t JOIN u USING (b) ORDER BY 1 DESC", "'b'\n'y'\n'x'")]
    [DataRow("SELECT DISTINCT * FROM t AS x, t AS y ORDER BY 1 LIMIT 2", "'a','b','a','b'\nNULL,'z',1,'x'\nNULL,'z',2,'y'", DisplayName = "Then ORDER BY and LIMIT")]
    [DataRow("SELECT DISTINCT a, b FROM v", "'a','b'\n3,'p'\n1,'r'\n2,'q'", DisplayName = "Rows differing in any column stay")]
    public void KeepFirst_Rows_DropsLaterEquals(string sql, string expected)
    {
        string result = Show(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    public void KeepFirst_UnknownCollation_IsSqliteError()
    {
        string message = ErrorOf("SELECT DISTINCT a COLLATE foo FROM t");

        Assert.AreEqual("no such collation sequence: foo", message, "Observed, sqlite3 3.50.4.");
    }
}
