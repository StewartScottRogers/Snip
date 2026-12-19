using static Snip.Csvkit.Sql.UnitTests.Execution.Select.SelectQueries;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Select;

/// <summary>
/// <c>*</c> and <c>table.*</c>: sqlite.org <c>lang_select.html</c> section 2.4 ("Generation of the set of result
/// rows"), SQLite 3.50.4 documentation; the errors were observed from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlStarExpansionTests
{
    [TestMethod]
    [DataRow("SELECT t.* FROM t", "'a','b'\n1,'x'\n2,'y'\nNULL,'z'")]
    [DataRow("SELECT x.*, y.a FROM t AS x, t AS y LIMIT 1", "'a','b','a'\n1,'x',1")]
    [DataRow("SELECT * FROM t AS x, t AS y LIMIT 1", "'a','b','a','b'\n1,'x',1,'x'")]
    [DataRow("SELECT t.* FROM (t JOIN u ON t.b=u.b)", "'a','b'\n1,'x'\n2,'y'")]
    [DataRow("SELECT u.* FROM t JOIN u USING (b)", "'b','c'\n'x',1.5\n'y',2.5", DisplayName = "table.* keeps a merged column")]
    [DataRow("SELECT * FROM (SELECT 1 a) x, (SELECT 2 b) x", "'a','b'\n1,2")]
    [DataRow("SELECT * FROM t x, (SELECT 1 a) x", "'a','b','a'\n1,'x',1\n2,'y',1\nNULL,'z',1", DisplayName = "A table and a subquery are of two kinds")]
    [DataRow("SELECT * FROM (SELECT 1 a), (SELECT 2 a)", "'a','a'\n1,2", DisplayName = "Subqueries without names")]
    public void Expand_Star_ListsTheColumns(string sql, string expected)
    {
        string result = Show(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("SELECT *", "no tables specified")]
    [DataRow("SELECT t.*", "no such table: t")]
    [DataRow("SELECT x.* FROM t", "no such table: x")]
    [DataRow("SELECT v.* FROM t", "no such table: v")]
    [DataRow("SELECT * FROM t, t", "ambiguous column name: main.t.a")]
    [DataRow("SELECT * FROM t JOIN t", "ambiguous column name: main.t.a")]
    [DataRow("SELECT * FROM t x, t X", "ambiguous column name: main.x.a")]
    [DataRow("SELECT * FROM t, main.t", "ambiguous column name: main.t.a")]
    [DataRow("SELECT * FROM t x, u x", "ambiguous column name: main.x.b")]
    [DataRow("SELECT x.* FROM t x, u x", "ambiguous column name: main.x.b")]
    [DataRow("SELECT * FROM t x JOIN t x USING (b)", "ambiguous column name: main.x.a")]
    [DataRow("SELECT * FROM t x JOIN u x ON 1", "ambiguous column name: main.x.b")]
    [DataRow("SELECT * FROM (SELECT 1 a) x, (SELECT 2 a) x", "ambiguous column name: *.x.a")]
    public void Expand_BadStar_IsSqliteError(string sql, string expected)
    {
        string message = ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }
}
