using Snip.Csvkit.Sql.Execution.Compound;
using static Snip.Csvkit.Sql.UnitTests.Execution.Compound.CompoundQueries;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Compound;

/// <summary>
/// Compound selects and subqueries: sqlite.org <c>lang_select.html</c> section 3 (every SELECT of a compound returns
/// as many columns) and <c>lang_expr.html</c> sections 11 to 13 (scalar, EXISTS and IN subqueries, which may read the
/// outer row), SQLite 3.50.4 documentation; rows and messages observed from the sqlite3 3.50.4 shell over
/// <see cref="CompoundQueries"/>. Each SELECT's names are checked before the widths are compared.
/// </summary>
[TestClass]
public sealed class SqlCompoundRunnerTests
{
    [TestMethod]
    [DataRow("SELECT a, (SELECT count(*) FROM u WHERE x > o.a) FROM t AS o", "'a','(SELECT count(*) FROM u WHERE x > o.a)'\n3,2\n1,3\n2,2\n1,3\nNULL,0\n1.0,3")]
    [DataRow("SELECT a FROM t AS o WHERE EXISTS (SELECT 1 FROM u WHERE u.x = o.a AND u.y = 'A')", "'a'\n1\n1\n1.0")]
    [DataRow("SELECT b FROM t WHERE a IN (SELECT x FROM u WHERE y > t.b)", "'b'\n'B'")]
    [DataRow("SELECT a, (SELECT group_concat(y, '') FROM u WHERE x <= o.a) FROM t AS o WHERE a IS NOT NULL", "'a','(SELECT group_concat(y, '''') FROM u WHERE x <= o.a)'\n3,'bA'\n1,'A'\n2,'bA'\n1,'A'\n1.0,'A'")]
    [DataRow("SELECT a, count(*) FROM t GROUP BY a HAVING EXISTS (SELECT 1 FROM u WHERE u.x = t.a)", "'a','count(*)'\n1,3\n2,1")]
    [DataRow("SELECT a, (SELECT max(x) FROM u WHERE x < t.a) FROM t GROUP BY a", "'a','(SELECT max(x) FROM u WHERE x < t.a)'\nNULL,NULL\n1,NULL\n2,1\n3,2")]
    [DataRow("SELECT (SELECT a FROM t WHERE a > x UNION SELECT 9 ORDER BY 1 LIMIT 1) FROM u", "'(SELECT a FROM t WHERE a > x UNION SELECT 9 ORDER BY 1 LIMIT 1)'\n3\n9\n2\n9")]
    public void Run_CorrelatedSubquery_ReadsTheOuterRow(string sql, string expected)
    {
        string result = Show(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("SELECT a FROM t UNION SELECT x, y FROM u", "SELECTs to the left and right of UNION do not have the same number of result columns")]
    [DataRow("SELECT a FROM t UNION ALL SELECT x, y FROM u", "SELECTs to the left and right of UNION ALL do not have the same number of result columns")]
    [DataRow("SELECT a FROM t INTERSECT SELECT x, y FROM u", "SELECTs to the left and right of INTERSECT do not have the same number of result columns")]
    [DataRow("SELECT a FROM t EXCEPT SELECT x, y FROM u", "SELECTs to the left and right of EXCEPT do not have the same number of result columns")]
    [DataRow("SELECT a FROM t UNION SELECT x FROM u UNION SELECT 1, 2", "SELECTs to the left and right of UNION do not have the same number of result columns")]
    [DataRow("SELECT nosuch FROM t UNION SELECT x, y FROM u", "no such column: nosuch")]
    [DataRow("SELECT a FROM t UNION SELECT nosuch, y FROM u", "no such column: nosuch")]
    [DataRow("SELECT a FROM t UNION SELECT * FROM u", "SELECTs to the left and right of UNION do not have the same number of result columns")]
    [DataRow("SELECT a, b FROM t UNION SELECT x FROM u ORDER BY nosuch", "SELECTs to the left and right of UNION do not have the same number of result columns")]
    public void Run_SidesOfDifferentWidths_IsSqliteError(string sql, string expected)
    {
        string message = ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }

    [TestMethod]
    public void Run_NullArgument_Throws()
    {
        SqlCompoundRunner runner = new();

        Assert.ThrowsExactly<ArgumentNullException>(() => runner.Run(null!, null!, null));
    }
}
