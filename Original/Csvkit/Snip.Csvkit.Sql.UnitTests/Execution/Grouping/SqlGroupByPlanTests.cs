using static Snip.Csvkit.Sql.UnitTests.Execution.Grouping.GroupingQueries;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Grouping;

/// <summary>
/// GROUP BY terms: sqlite.org <c>lang_select.html</c> section 2.4 (terms read as ORDER BY's, NULLs equal, the usual
/// collation rules, no aggregate), SQLite 3.50.4 documentation; ordinals, aliases, messages, the equality of 1 and 1.0
/// and the groups' order observed from the sqlite3 3.50.4 shell over <see cref="GroupingQueries"/>.
/// </summary>
[TestClass]
public sealed class SqlGroupByPlanTests
{
    [TestMethod]
    [DataRow("SELECT b, a FROM t GROUP BY 2", "'b','a'\n'n',NULL\n'y',1\n'x',2")]
    [DataRow("SELECT * FROM t GROUP BY 1", "'a','b','c'\nNULL,'n',1\n1,'y',3\n2,'x',5")]
    [DataRow("SELECT a, b FROM t GROUP BY 'b'", "'a','b'\n2,'x'")]
    [DataRow("SELECT c AS a, count(*) FROM t GROUP BY a", "'a','count(*)'\n1,1\n3,3\n5,2")]
    [DataRow("SELECT a+1 AS q, count(*) FROM t GROUP BY q", "'q','count(*)'\nNULL,1\n2,3\n3,2")]
    [DataRow("SELECT a, c, count(*) FROM t GROUP BY a, c", "'a','c','count(*)'\nNULL,1,1\n1,3,2\n1.0,7,1\n2,5,1\n2,9,1")]
    [DataRow("SELECT a FROM t GROUP BY a", "'a'\nNULL\n1\n2")]
    [DataRow("SELECT k, group_concat(v) FROM g GROUP BY k", "'k','group_concat(v)'\n1,'b,c'\n'1','a'\n'A','d'\n'a','e'\nX'31','f'")]
    [DataRow("SELECT k, group_concat(v) FROM g GROUP BY k COLLATE NOCASE", "'k','group_concat(v)'\n1,'b,c'\n'1','a'\n'A','d,e'\nX'31','f'")]
    [DataRow("SELECT k COLLATE NOCASE, count(*) FROM g GROUP BY 1", "'k COLLATE NOCASE','count(*)'\n1,2\n'1',1\n'A',2\nX'31',1")]
    [DataRow("SELECT k, count(*) FROM g GROUP BY 1 COLLATE NOCASE", "'k','count(*)'\n1,2\n'1',1\n'A',2\nX'31',1")]
    [DataRow("SELECT * FROM g GROUP BY 1 COLLATE NOCASE", "'k','v'\n1,'b'\n'1','a'\n'A','d'\nX'31','f'")]
    public void Group_ByTerms_GroupsAsTheShellDoes(string sql, string expected)
    {
        string result = Show(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("SELECT a FROM t GROUP BY 3", "1st GROUP BY term out of range - should be between 1 and 1")]
    [DataRow("SELECT a FROM e GROUP BY 0", "1st GROUP BY term out of range - should be between 1 and 1")]
    [DataRow("SELECT a FROM e GROUP BY -1", "1st GROUP BY term out of range - should be between 1 and 1")]
    [DataRow("SELECT a FROM e GROUP BY 2 COLLATE NOCASE", "1st GROUP BY term out of range - should be between 1 and 1")]
    [DataRow("SELECT a, b FROM e GROUP BY 1, 3", "2nd GROUP BY term out of range - should be between 1 and 2")]
    [DataRow("SELECT count(*) FROM t GROUP BY 1", "aggregate functions are not allowed in the GROUP BY clause")]
    [DataRow("SELECT a FROM t GROUP BY count(*)", "aggregate functions are not allowed in the GROUP BY clause")]
    [DataRow("SELECT count(*) AS n FROM t GROUP BY n", "aggregate functions are not allowed in the GROUP BY clause")]
    [DataRow("SELECT group_concat(DISTINCT a, 'x') FROM e GROUP BY nosuch", "no such column: nosuch")]
    [DataRow("SELECT a FROM e GROUP BY nosuch", "no such column: nosuch")]
    [DataRow("SELECT a FROM e GROUP BY a HAVING nosuchh ORDER BY nosucho", "no such column: nosuchh")]
    [DataRow("SELECT a FROM e GROUP BY nosuch2 ORDER BY nosucho", "no such column: nosucho")]
    [DataRow("SELECT a FROM t GROUP BY a COLLATE nosuch", "no such collation sequence: nosuch")]
    public void Group_BadTerm_IsSqliteError(string sql, string expected)
    {
        string message = ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }
}
