using static Snip.Csvkit.Sql.UnitTests.Execution.Compound.CompoundQueries;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Compound;

/// <summary>
/// ORDER BY, LIMIT and OFFSET on a compound select: sqlite.org <c>lang_select.html</c> sections 4 (each term an
/// ordinal, an alias or an expression of a result column, searched left SELECT first; the term's COLLATE, else the
/// column's) and 5 (LIMIT over the whole compound), SQLite 3.50.4 documentation; rows and messages observed from the
/// sqlite3 3.50.4 shell over <see cref="CompoundQueries"/>. Rows equal under ORDER BY keep their order: the rows'
/// order column by column for UNION, the sides' order for UNION ALL.
/// </summary>
[TestClass]
public sealed class SqlCompoundOrderingTests
{
    [TestMethod]
    [DataRow("SELECT a, b FROM t UNION SELECT x, y FROM u ORDER BY b", "'a','b'\n1,'A'\n2,'B'\n1,'a'\n2,'b'\n3,'c'\n4,'d'\n5,'e'\nNULL,'n'\n1.0,'z'")]
    [DataRow("SELECT a, b FROM t UNION SELECT x, y FROM u ORDER BY y DESC", "'a','b'\n1.0,'z'\nNULL,'n'\n5,'e'\n4,'d'\n3,'c'\n2,'b'\n1,'a'\n2,'B'\n1,'A'")]
    [DataRow("SELECT a, b FROM t UNION SELECT x, y FROM u ORDER BY 1 DESC, 2", "'a','b'\n5,'e'\n4,'d'\n3,'c'\n2,'B'\n2,'b'\n1,'A'\n1,'a'\n1.0,'z'\nNULL,'n'")]
    [DataRow("SELECT a AS k, b FROM t UNION ALL SELECT x, y FROM u ORDER BY k LIMIT 3 OFFSET 2", "'k','b'\n1,'a'\n1.0,'z'\n1,'A'")]
    [DataRow("SELECT a, b FROM t UNION SELECT x, y FROM u ORDER BY t.a", "'a','b'\nNULL,'n'\n1,'A'\n1,'a'\n1.0,'z'\n2,'B'\n2,'b'\n3,'c'\n4,'d'\n5,'e'")]
    [DataRow("SELECT a, b FROM t UNION SELECT x, y FROM u ORDER BY u.x", "'a','b'\nNULL,'n'\n1,'A'\n1,'a'\n1.0,'z'\n2,'B'\n2,'b'\n3,'c'\n4,'d'\n5,'e'")]
    [DataRow("SELECT a, b FROM t UNION SELECT x, y FROM u ORDER BY A", "'a','b'\nNULL,'n'\n1,'A'\n1,'a'\n1.0,'z'\n2,'B'\n2,'b'\n3,'c'\n4,'d'\n5,'e'")]
    [DataRow("SELECT a, b FROM t UNION SELECT x, y FROM u ORDER BY b COLLATE NOCASE", "'a','b'\n1,'A'\n1,'a'\n2,'B'\n2,'b'\n3,'c'\n4,'d'\n5,'e'\nNULL,'n'\n1.0,'z'")]
    [DataRow("SELECT a, b FROM t UNION ALL SELECT x, y FROM u ORDER BY a", "'a','b'\nNULL,'n'\n1,'a'\n1,'a'\n1.0,'z'\n1,'A'\n2,'B'\n2,'b'\n3,'c'\n4,'d'\n5,'e'")]
    [DataRow("SELECT a, b FROM t UNION ALL SELECT x, y FROM u ORDER BY a NULLS LAST, b DESC", "'a','b'\n1.0,'z'\n1,'a'\n1,'a'\n1,'A'\n2,'b'\n2,'B'\n3,'c'\n4,'d'\n5,'e'\nNULL,'n'")]
    [DataRow("SELECT b FROM t UNION ALL SELECT y FROM u ORDER BY 1", "'b'\n'A'\n'B'\n'a'\n'a'\n'b'\n'c'\n'd'\n'e'\n'n'\n'z'")]
    [DataRow("SELECT a+1, b FROM t UNION SELECT x, y FROM u ORDER BY a+1", "'a+1','b'\nNULL,'n'\n1,'A'\n2,'a'\n2,'b'\n2.0,'z'\n3,'B'\n4,'c'\n4,'d'\n5,'e'")]
    [DataRow("SELECT * FROM t UNION SELECT x, y FROM u ORDER BY b", "'a','b'\n1,'A'\n2,'B'\n1,'a'\n2,'b'\n3,'c'\n4,'d'\n5,'e'\nNULL,'n'\n1.0,'z'")]
    [DataRow("SELECT a, b FROM t UNION SELECT * FROM u ORDER BY y", "'a','b'\n1,'A'\n2,'B'\n1,'a'\n2,'b'\n3,'c'\n4,'d'\n5,'e'\nNULL,'n'\n1.0,'z'")]
    [DataRow("SELECT a, b FROM t UNION SELECT * FROM u ORDER BY u.y", "'a','b'\n1,'A'\n2,'B'\n1,'a'\n2,'b'\n3,'c'\n4,'d'\n5,'e'\nNULL,'n'\n1.0,'z'")]
    [DataRow("SELECT y AS k FROM u UNION ALL SELECT b FROM t ORDER BY k", "'k'\n'A'\n'B'\n'a'\n'a'\n'b'\n'c'\n'd'\n'e'\n'n'\n'z'")]
    [DataRow("SELECT y COLLATE NOCASE AS k FROM u UNION ALL SELECT b FROM t ORDER BY k", "'k'\n'A'\n'a'\n'a'\n'b'\n'B'\n'c'\n'd'\n'e'\n'n'\n'z'")]
    [DataRow("SELECT b FROM t UNION ALL SELECT x FROM u ORDER BY 1", "'b'\n1\n2\n4\n5\n'B'\n'a'\n'a'\n'c'\n'n'\n'z'")]
    [DataRow("SELECT 'B' UNION ALL SELECT x FROM u UNION ALL SELECT 'a' ORDER BY 1", "'''B'''\n1\n2\n4\n5\n'a'\n'B'")]
    [DataRow("VALUES (2), (1) UNION ALL SELECT 3 ORDER BY 1", "'column1'\n1\n2\n3")]
    [DataRow("SELECT a FROM t UNION ALL SELECT x FROM u LIMIT 2", "'a'\n3\n1")]
    [DataRow("SELECT a FROM t UNION ALL SELECT x FROM u LIMIT 2, 3", "'a'\n2\n1\nNULL")]
    [DataRow("VALUES (7) UNION SELECT a FROM t ORDER BY a", "'column1'\nNULL\n1\n2\n3\n7", DisplayName = "A VALUES has no column ORDER BY can name; the next SELECT is searched")]
    [DataRow("SELECT t.a, b FROM t UNION SELECT x, y FROM u ORDER BY t.a", "'a','b'\nNULL,'n'\n1,'A'\n1,'a'\n1.0,'z'\n2,'B'\n2,'b'\n3,'c'\n4,'d'\n5,'e'")]
    [DataRow("SELECT t.a, b FROM t UNION SELECT x, y FROM u ORDER BY a", "'a','b'\nNULL,'n'\n1,'A'\n1,'a'\n1.0,'z'\n2,'B'\n2,'b'\n3,'c'\n4,'d'\n5,'e'")]
    [DataRow("SELECT t.a, t.b FROM t UNION SELECT u.x, u.y FROM u ORDER BY u.y", "'a','b'\n1,'A'\n2,'B'\n1,'a'\n2,'b'\n3,'c'\n4,'d'\n5,'e'\nNULL,'n'\n1.0,'z'")]
    [DataRow("SELECT a, b FROM t UNION SELECT u.x, y FROM u ORDER BY u.x DESC", "'a','b'\n5,'e'\n4,'d'\n3,'c'\n2,'B'\n2,'b'\n1,'A'\n1,'a'\n1.0,'z'\nNULL,'n'")]
    [DataRow("SELECT a, b FROM t UNION SELECT x, y FROM u ORDER BY main.t.a", "'a','b'\nNULL,'n'\n1,'A'\n1,'a'\n1.0,'z'\n2,'B'\n2,'b'\n3,'c'\n4,'d'\n5,'e'")]
    [DataRow("SELECT t.a, u.x FROM t JOIN u ON t.a = u.x UNION SELECT 9, 9 ORDER BY u.x DESC", "'a','x'\n9,9\n2,2\n1,1")]
    [DataRow("SELECT a+1, b FROM t UNION SELECT x, y FROM u ORDER BY b DESC LIMIT 3", "'a+1','b'\n2.0,'z'\nNULL,'n'\n5,'e'")]
    public void Run_OrderByAndLimit_ReturnsTheShellsRows(string sql, string expected)
    {
        string result = Show(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("SELECT a FROM t UNION SELECT x FROM u ORDER BY nosuch", "1st ORDER BY term does not match any column in the result set")]
    [DataRow("SELECT a, b FROM t UNION SELECT x, y FROM u ORDER BY a + 1", "1st ORDER BY term does not match any column in the result set")]
    [DataRow("SELECT a, b FROM t UNION SELECT x, y FROM u ORDER BY 3", "1st ORDER BY term out of range - should be between 1 and 2")]
    [DataRow("SELECT a, b FROM t UNION SELECT x, y FROM u ORDER BY 0", "1st ORDER BY term out of range - should be between 1 and 2")]
    [DataRow("SELECT a, b FROM t UNION SELECT x, y FROM u ORDER BY x, nosuch", "2nd ORDER BY term does not match any column in the result set")]
    [DataRow("SELECT a, b FROM t UNION SELECT x, y FROM u ORDER BY e.a", "1st ORDER BY term does not match any column in the result set")]
    [DataRow("SELECT a FROM t UNION ALL SELECT x FROM u LIMIT 'x'", "datatype mismatch")]
    [DataRow("SELECT a FROM t UNION ALL SELECT x FROM u LIMIT nosuch", "no such column: nosuch")]
    [DataRow("SELECT a COLLATE nosuch FROM t UNION SELECT x FROM u", "no such collation sequence: nosuch")]
    [DataRow("SELECT a FROM t UNION SELECT x FROM u ORDER BY 1 COLLATE nosuch", "no such collation sequence: nosuch")]
    [DataRow("SELECT a, b FROM t UNION SELECT x, y FROM u ORDER BY main.e.a", "1st ORDER BY term does not match any column in the result set")]
    [DataRow("SELECT t.a, u.x FROM t JOIN u ON t.a = u.x UNION SELECT 1, 2 ORDER BY u.a", "1st ORDER BY term does not match any column in the result set")]
    public void Run_BadOrderByOrLimit_IsSqliteError(string sql, string expected)
    {
        string message = ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }
}
