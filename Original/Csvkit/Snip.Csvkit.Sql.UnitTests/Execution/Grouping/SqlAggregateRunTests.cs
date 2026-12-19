using static Snip.Csvkit.Sql.UnitTests.Execution.Grouping.GroupingQueries;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Grouping;

/// <summary>
/// One aggregate call over a group: sqlite.org <c>lang_aggfunc.html</c> (DISTINCT, ORDER BY and FILTER clauses, min()
/// and max() under the argument's collation) and <c>lang_expr.html</c> section 15, SQLite 3.50.4 documentation; rows
/// and messages observed from the sqlite3 3.50.4 shell over <see cref="GroupingQueries"/>. Names inside ORDER BY and
/// FILTER are checked; no aggregate may stand there or in the arguments; DISTINCT takes one argument.
/// </summary>
[TestClass]
public sealed class SqlAggregateRunTests
{
    [TestMethod]
    [DataRow("SELECT a, avg(c), total(c), sum(c) FROM t GROUP BY a", "'a','avg(c)','total(c)','sum(c)'\nNULL,1.0,1.0,1\n1,4.33333333333333,13.0,13\n2,7.0,14.0,14")]
    [DataRow("SELECT count(DISTINCT a), sum(DISTINCT c), count(a) FROM t", "'count(DISTINCT a)','sum(DISTINCT c)','count(a)'\n2,25,5")]
    [DataRow("SELECT count(*) FROM t GROUP BY (SELECT count(*) FROM e)", "'count(*)'\n6")]
    [DataRow("SELECT count(*) FILTER (WHERE c > 3), sum(c) FILTER (WHERE a = 1) FROM t", "'count(*) FILTER (WHERE c > 3)','sum(c) FILTER (WHERE a = 1)'\n3,13")]
    [DataRow("SELECT a, group_concat(b ORDER BY b DESC) FROM t GROUP BY a", "'a','group_concat(b ORDER BY b DESC)'\nNULL,'n'\n1,'y,w,v'\n2,'z,x'")]
    [DataRow("SELECT group_concat(DISTINCT b ORDER BY b DESC) FROM t", "'group_concat(DISTINCT b ORDER BY b DESC)'\n'z,y,x,w,v,n'")]
    [DataRow("SELECT group_concat(b, '' ORDER BY c, b) FROM t", "'group_concat(b, '''' ORDER BY c, b)'\n'nwyxvz'")]
    [DataRow("SELECT group_concat(b, '' ORDER BY a DESC NULLS FIRST, c DESC) FROM t", "'group_concat(b, '''' ORDER BY a DESC NULLS FIRST, c DESC)'\n'nzxvyw'")]
    [DataRow("SELECT group_concat(k, '' ORDER BY k COLLATE NOCASE) FROM g", "'group_concat(k, '''' ORDER BY k COLLATE NOCASE)'\n'11.01Aa1'")]
    [DataRow("SELECT max(c) FILTER (WHERE a = 1), b FROM t", "'max(c) FILTER (WHERE a = 1)','b'\n7,'v'")]
    [DataRow("SELECT max(c) FILTER (WHERE 0), b FROM t", "'max(c) FILTER (WHERE 0)','b'\nNULL,'x'")]
    [DataRow("SELECT max(k), min(k COLLATE NOCASE) FROM g", "'max(k)','min(k COLLATE NOCASE)'\nX'31',1")]
    public void Compute_AggregateCall_IsTheShellsValue(string sql, string expected)
    {
        string result = Show(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("SELECT group_concat(DISTINCT b, '-') FROM t", "DISTINCT aggregates must have exactly one argument")]
    [DataRow("SELECT group_concat(DISTINCT b, '-') FROM e", "DISTINCT aggregates must have exactly one argument")]
    [DataRow("SELECT count(count(*)) FROM e", "misuse of aggregate function count()")]
    [DataRow("SELECT count(count(*)) FROM e ORDER BY nosuch", "misuse of aggregate function count()")]
    [DataRow("SELECT count(*) FILTER (WHERE count(*) > 0) FROM t", "misuse of aggregate function count()")]
    [DataRow("SELECT group_concat(b ORDER BY count(*)) FROM t", "misuse of aggregate function count()")]
    [DataRow("SELECT count(*) FILTER (WHERE nosuch) FROM e", "no such column: nosuch")]
    [DataRow("SELECT group_concat(a ORDER BY nosuch) FROM e", "no such column: nosuch")]
    [DataRow("SELECT count(*) FROM e HAVING count(count(*))", "misuse of aggregate function count()")]
    [DataRow("SELECT nofunc(nosuch) FROM e", "no such column: nosuch")]
    [DataRow("SELECT count(DISTINCT a, b) FROM t", "wrong number of arguments to function count()")]
    [DataRow("SELECT abs(a) FILTER (WHERE 1) FROM t", "FILTER may not be used with non-aggregate abs()")]
    [DataRow("SELECT min(b COLLATE nosuch) FROM t", "no such collation sequence: nosuch")]
    public void Compute_BadAggregateCall_IsSqliteError(string sql, string expected)
    {
        string message = ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }
}
