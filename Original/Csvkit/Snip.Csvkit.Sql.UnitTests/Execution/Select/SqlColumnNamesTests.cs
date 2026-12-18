using Snip.Csvkit.Sql.Execution.Select;
using static Snip.Csvkit.Sql.UnitTests.Execution.Select.SelectQueries;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Select;

/// <summary>
/// Result column names: sqlite.org <c>lang_select.html</c>, "The result set column names", which leaves them to the
/// implementation, so every row is observed from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlColumnNamesTests
{
    [TestMethod]
    [DataRow("SELECT a FROM t LIMIT 1", "'a'\n1", DisplayName = "a")]
    [DataRow("SELECT t.a FROM t LIMIT 1", "'a'\n1", DisplayName = "t.a")]
    [DataRow("SELECT a AS x FROM t LIMIT 1", "'x'\n1", DisplayName = "a AS x")]
    [DataRow("SELECT 1+1", "'1+1'\n2", DisplayName = "1+1")]
    [DataRow("SELECT * FROM t LIMIT 1", "'a','b'\n1,'x'", DisplayName = "*")]
    [DataRow("SELECT * FROM t LEFT JOIN u ON t.b=u.b LIMIT 1", "'a','b','b','c'\n1,'x','x',1.5", DisplayName = "Duplicate names stay")]
    [DataRow("SELECT a, t.a, a AS x, 1+1, a+1 , *, b FROM t JOIN u USING(b) LIMIT 1", "'a','a','x','1+1','a+1','a','b','c','b'\n1,1,1,2,2,1,'x',1.5,'x'")]
    [DataRow("SELECT  a  +  1 ,  a  FROM t LIMIT 1", "'a  +  1','a'\n2,1", DisplayName = "The expression as written")]
    [DataRow("SELECT 1 AS x, 2 AS X", "'x','X'\n1,2")]
    [DataRow("SELECT 1+1, 'x'", "'1+1','''x'''\n2,'x'")]
    [DataRow("SELECT mixed, MIXED, w.mixed, \"q d\", +mixed, mixed COLLATE nocase, CAST(mixed AS TEXT), mixed AS Alias, mixed alias2 FROM w", "'Mixed','Mixed','Mixed','q d','+mixed','mixed COLLATE nocase','CAST(mixed AS TEXT)','Alias','alias2'\n1,1,1,2,1,1,'1',1,1", DisplayName = "A bare column takes its declared name")]
    [DataRow("SELECT \"zz\", true, \"a\", \"A\" FROM t LIMIT 1", "'\"zz\"','true','a','a'\n'zz',1,1,1", DisplayName = "A string or TRUE that is no column is as written")]
    [DataRow("SELECT A FROM (SELECT a FROM t) LIMIT 1", "'a'\n1", DisplayName = "A subquery column's name")]
    [DataRow("SELECT A FROM (SELECT a AS A2, a FROM t) LIMIT 1", "'a'\n1")]
    [DataRow("SELECT (SELECT t.a) FROM t LIMIT 1", "'(SELECT t.a)'\n1")]
    public void NameOf_ResultColumn_IsSqlitesName(string sql, string expected)
    {
        string result = Show(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("SELECT * FROM (SELECT a, a, a, b AS a, a AS \"a:1\" FROM t) LIMIT 1", "'a','a:1','a:2','a:3','a:4'\n1,1,1,'x',1")]
    [DataRow("SELECT * FROM (SELECT a, a, b, b FROM t) LIMIT 1", "'a','a:1','b','b:1'\n1,1,'x','x'")]
    [DataRow("SELECT * FROM (SELECT a AS \"a:2\", a, a FROM t) LIMIT 1", "'a:2','a','a:1'\n1,1,1")]
    [DataRow("SELECT * FROM (SELECT 1 AS x, 2 AS X)", "'x','X:1'\n1,2", DisplayName = "Duplicates ignore ASCII case")]
    [DataRow("SELECT * FROM (SELECT a AS \"x:\", a AS \"x:\", a AS \"y:1x\",  a AS \"y:1x\" FROM t) LIMIT 1", "'x:','x:1','y:1x','y:1x:1'\n1,1,1,1")]
    [DataRow("SELECT * FROM (SELECT * FROM t JOIN u ON t.b=u.b)", "'a','b','b:1','c'\n1,'x','x',1.5\n2,'y','y',2.5")]
    [DataRow("SELECT * FROM (SELECT a+1, 1+1, 'x', NULL, (a) FROM t) LIMIT 1", "'a+1','1+1','''x''','NULL','a'\n2,2,'x',NULL,1")]
    [DataRow("SELECT * FROM (SELECT a COLLATE nocase, +a, CAST(a AS TEXT), t.A, \"a\", a AS \"\" FROM t) LIMIT 1", "'a','+a','CAST(a AS TEXT)','A:1','a:2',''\n1,1,'1',1,1,1", DisplayName = "As written, past COLLATE")]
    [DataRow("SELECT * FROM (SELECT mixed FROM w)", "'mixed'\n1", DisplayName = "Not the declared name")]
    [DataRow("SELECT * FROM (SELECT \"zz\", true, \"a\" FROM t LIMIT 1)", "'zz','column2','a'\n'zz',1,1", DisplayName = "TRUE that is no column is columnN")]
    [DataRow("SELECT * FROM (SELECT (SELECT t.a) FROM t LIMIT 1)", "'(SELECT t.a)'\n1")]
    public void SourceNameOf_SubqueryColumn_IsMadeUnique(string sql, string expected)
    {
        string result = Show(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    public void MakeUnique_PastTheFourthRepeat_KeepsCounting()
    {
        string[] names = SqlColumnNames.MakeUnique(["a", "a", "a", "a", "a", "a", "a"]);

        CollectionAssert.AreEqual(new[] { "a", "a:1", "a:2", "a:3", "a:4", "a:5", "a:6" }, names, "SQLite picks a random number past :4 (observed), which no test can pin.");
    }

    [TestMethod]
    public void SourceNameOf_TrueThatIsAColumn_IsStillColumnN()
    {
        FakeTableSource tables = Tables().WithTable("b", [Column("true", Snip.Csvkit.Sql.Storage.SqlAffinity.Integer)], [I(7)]);

        string result = Show("SELECT * FROM (SELECT true FROM b)", Environment(tables));

        Assert.AreEqual("'column1'\n7", result, "Observed, sqlite3 3.50.4.");
    }
}
