using Snip.Csvkit.Sql.Execution.Grouping;
using static Snip.Csvkit.Sql.UnitTests.Execution.Grouping.GroupingQueries;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Grouping;

/// <summary>
/// Aggregate queries: sqlite.org <c>lang_select.html</c> sections 2.4 (an aggregate query: GROUP BY or an aggregate
/// result column; one row over no rows; HAVING) and 2.5 (bare columns, min() and max()), SQLite 3.50.4 documentation.
/// Rows are the sqlite3 3.50.4 shell's for <see cref="GroupingQueries"/> (observed). SQLite promises no row order
/// without ORDER BY and names no bare-column row but min()'s and max()'s; these pin the shell's, which csvsql prints:
/// groups in GROUP BY order, a bare column from the group's first row, or from the row the last min()/max() written took.
/// </summary>
[TestClass]
public sealed class SqlGroupingStageTests
{
    [TestMethod]
    [DataRow("SELECT a, b, count(*) FROM t GROUP BY a", "'a','b','count(*)'\nNULL,'n',1\n1,'y',3\n2,'x',2")]
    [DataRow("SELECT a, group_concat(b) FROM t GROUP BY a", "'a','group_concat(b)'\nNULL,'n'\n1,'y,w,v'\n2,'x,z'")]
    [DataRow("SELECT b, count(*) FROM t", "'b','count(*)'\n'x',6")]
    [DataRow("SELECT min(c), b FROM t", "'min(c)','b'\n1,'n'")]
    [DataRow("SELECT max(c), b FROM t", "'max(c)','b'\n9,'z'")]
    [DataRow("SELECT a, min(c), b FROM t GROUP BY a", "'a','min(c)','b'\nNULL,1,'n'\n1,3,'y'\n2,5,'x'")]
    [DataRow("SELECT min(c), max(c), b FROM t", "'min(c)','max(c)','b'\n1,9,'z'")]
    [DataRow("SELECT max(c), min(c), b FROM t", "'max(c)','min(c)','b'\n9,1,'n'")]
    [DataRow("SELECT min(c)+max(c), b FROM t", "'min(c)+max(c)','b'\n10,'z'")]
    [DataRow("SELECT max(c), min(c), max(c), b FROM t", "'max(c)','min(c)','max(c)','b'\n9,1,9,'n'")]
    [DataRow("SELECT max(x), y FROM n", "'max(x)','y'\n5,'r'")]
    [DataRow("SELECT min(x), y FROM m", "'min(x)','y'\n3,'r'")]
    [DataRow("SELECT max(x), y FROM m", "'max(x)','y'\n5,'p'")]
    [DataRow("SELECT count(*), sum(a), b FROM e", "'count(*)','sum(a)','b'\n0,NULL,NULL")]
    [DataRow("SELECT a, count(*) FROM e GROUP BY a", "'a','count(*)'")]
    [DataRow("SELECT count(*) FROM t WHERE 0", "'count(*)'\n0")]
    [DataRow("SELECT count(*) FROM e HAVING count(*) = 0", "'count(*)'\n0")]
    [DataRow("SELECT min(c), b FROM t HAVING max(c) > 0", "'min(c)','b'\n1,'z'")]
    [DataRow("SELECT b, min(c) FROM t GROUP BY a ORDER BY max(c)", "'b','min(c)'\n'n',1\n'v',3\n'z',5")]
    [DataRow("SELECT max(c) AS m, b FROM t ORDER BY m", "'m','b'\n9,'z'")]
    [DataRow("SELECT max(b COLLATE NOCASE), c FROM t", "'max(b COLLATE NOCASE)','c'\n'z',9")]
    [DataRow("SELECT min(DISTINCT c), b FROM t", "'min(DISTINCT c)','b'\n1,'n'")]
    [DataRow("SELECT a, count(*) AS n FROM t GROUP BY a HAVING n > 1", "'a','n'\n1,3\n2,2")]
    [DataRow("SELECT a AS z, count(*) FROM t GROUP BY a HAVING z > 1", "'z','count(*)'\n2,2")]
    [DataRow("SELECT a, count(*) FROM t GROUP BY a HAVING b = 'x'", "'a','count(*)'\n2,2")]
    [DataRow("SELECT DISTINCT count(*) FROM t GROUP BY a", "'count(*)'\n1\n3\n2")]
    [DataRow("SELECT a, count(*) FROM t GROUP BY a ORDER BY 2 DESC", "'a','count(*)'\n1,3\n2,2\nNULL,1")]
    [DataRow("SELECT a, b, sum(c) FROM t WHERE c > 3 GROUP BY a", "'a','b','sum(c)'\n1.0,'v',7\n2,'x',14")]
    [DataRow("SELECT a, (SELECT count(*) FROM t AS i WHERE i.a = t.a) FROM t GROUP BY a", "'a','(SELECT count(*) FROM t AS i WHERE i.a = t.a)'\nNULL,0\n1,3\n2,2")]
    [DataRow("SELECT a, count(*) FROM t GROUP BY a HAVING (SELECT count(*) FROM e) = 0 AND sum(c) > 6", "'a','count(*)'\n1,3\n2,2")]
    [DataRow("SELECT a, sum(c) FROM t GROUP BY a ORDER BY sum(c) DESC", "'a','sum(c)'\n2,14\n1,13\nNULL,1")]
    [DataRow("VALUES (count(*))", "'column1'\n1")]
    [DataRow("VALUES (count(*), 'a')", "'column1','column2'\n1,'a'")]
    [DataRow("SELECT * FROM (VALUES (sum(5), 3))", "'column1','column2'\n5,3")]
    [DataRow("VALUES (count(*) FILTER (WHERE 0))", "'column1'\n0")]
    public void Group_AggregateQuery_ReturnsTheShellsRows(string sql, string expected)
    {
        string result = Show(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("SELECT a FROM t HAVING a", "HAVING clause on a non-aggregate query")]
    [DataRow("SELECT a FROM t HAVING count(*) > 1", "HAVING clause on a non-aggregate query")]
    [DataRow("SELECT a FROM e WHERE nosuchw HAVING a", "HAVING clause on a non-aggregate query")]
    [DataRow("SELECT nosuch FROM e HAVING a", "no such column: nosuch")]
    [DataRow("SELECT a FROM t ORDER BY count(*)", "misuse of aggregate: count()")]
    [DataRow("SELECT a FROM e ORDER BY count(*) + max(a)", "misuse of aggregate: max()")]
    [DataRow("SELECT a FROM e ORDER BY sum(a), count(*)", "misuse of aggregate: count()")]
    [DataRow("SELECT a FROM e ORDER BY count(*), nosuch", "no such column: nosuch")]
    [DataRow("VALUES (count(*)), (2)", "misuse of aggregate: count()")]
    [DataRow("VALUES (count(*)), (sum(1))", "misuse of aggregate: sum()")]
    [DataRow("VALUES (count(*)), (nosuch)", "no such column: nosuch")]
    [DataRow("VALUES (1), (count(count(*)))", "misuse of aggregate function count()")]
    public void Group_NotAnAggregateQuery_IsSqliteError(string sql, string expected)
    {
        string message = ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }

    [TestMethod]
    public void Group_NullArgument_Throws()
    {
        SqlGroupingStage stage = new();

        Assert.ThrowsExactly<ArgumentNullException>(() => stage.Group(null!, [], [], null!));
    }
}
