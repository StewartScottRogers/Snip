using static Snip.Csvkit.Sql.UnitTests.Execution.Compound.CompoundQueries;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Compound;

/// <summary>
/// Compound operators: sqlite.org <c>lang_select.html</c> section 3 (UNION ALL keeps every row; UNION, INTERSECT and
/// EXCEPT drop duplicates, NULLs equal, no affinity; the collation the = operator would choose, without COLLATE's
/// precedence; grouped from the left), SQLite 3.50.4 documentation. Rows are the sqlite3 3.50.4 shell's over
/// <see cref="CompoundQueries"/> (observed): SQLite promises no order without ORDER BY, and csvsql prints the shell's,
/// which here is the rows' order column by column; which of two equal values (1 and 1.0) comes out is the shell's too.
/// A compound in FROM keeps the left SELECT's names and collations, and an affinity both sides allow (observed).
/// </summary>
[TestClass]
public sealed class SqlCompoundOperationTests
{
    [TestMethod]
    [DataRow("SELECT a, b FROM t UNION SELECT x, y FROM u", "'a','b'\nNULL,'n'\n1,'A'\n1,'a'\n1.0,'z'\n2,'B'\n2,'b'\n3,'c'\n4,'d'\n5,'e'")]
    [DataRow("SELECT a, b FROM t UNION ALL SELECT x, y FROM u", "'a','b'\n3,'c'\n1,'a'\n2,'B'\n1,'a'\nNULL,'n'\n1.0,'z'\n2,'b'\n5,'e'\n1,'A'\n4,'d'")]
    [DataRow("SELECT a FROM t INTERSECT SELECT x FROM u", "'a'\n1.0\n2")]
    [DataRow("SELECT a FROM t EXCEPT SELECT x FROM u", "'a'\nNULL\n3")]
    [DataRow("SELECT b FROM t EXCEPT SELECT y FROM u", "'b'\n'B'\n'a'\n'c'\n'n'\n'z'")]
    [DataRow("SELECT y FROM u UNION SELECT b FROM t", "'y'\n'A'\n'B'\n'a'\n'b'\n'c'\n'd'\n'e'\n'n'\n'z'")]
    [DataRow("SELECT x FROM u UNION SELECT b FROM t", "'x'\n1\n2\n4\n5\n'a'\n'B'\n'c'\n'n'\n'z'")]
    [DataRow("SELECT b FROM t UNION SELECT x FROM u", "'b'\n1\n2\n4\n5\n'B'\n'a'\n'c'\n'n'\n'z'")]
    [DataRow("SELECT 'b' UNION SELECT x FROM u", "'''b'''\n1\n2\n4\n5\n'b'")]
    [DataRow("SELECT y FROM u UNION SELECT 'B' COLLATE NOCASE", "'y'\n'A'\n'B'\n'b'\n'd'\n'e'")]
    [DataRow("SELECT y COLLATE NOCASE FROM u UNION SELECT x FROM u", "'y COLLATE NOCASE'\n1\n2\n4\n5\n'A'\n'b'\n'd'\n'e'")]
    [DataRow("SELECT a FROM t UNION ALL SELECT a FROM t UNION SELECT x FROM u", "'a'\nNULL\n1\n2\n3\n4\n5")]
    [DataRow("SELECT a FROM t UNION SELECT x FROM u UNION ALL SELECT a FROM t", "'a'\nNULL\n1\n2\n3\n4\n5\n3\n1\n2\n1\nNULL\n1.0")]
    [DataRow("SELECT 1 UNION SELECT 1.0", "'1'\n1.0")]
    [DataRow("SELECT 1.0 UNION SELECT 1", "'1.0'\n1")]
    [DataRow("SELECT 1 UNION SELECT 1.0 ORDER BY 1", "'1'\n1.0")]
    [DataRow("SELECT 1.0 UNION SELECT 1 ORDER BY 1", "'1.0'\n1")]
    [DataRow("VALUES (1), (1.0) INTERSECT SELECT 1", "'column1'\n1.0")]
    [DataRow("VALUES (1.0), (1) INTERSECT SELECT 1", "'column1'\n1")]
    [DataRow("VALUES (1), (1.0), (2) EXCEPT SELECT 2", "'column1'\n1.0")]
    [DataRow("VALUES (1), (1.0), (2) EXCEPT SELECT 2 ORDER BY 1", "'column1'\n1")]
    [DataRow("VALUES (1), (1.0), (2) INTERSECT SELECT 1 ORDER BY 1", "'column1'\n1")]
    [DataRow("SELECT NULL UNION SELECT NULL UNION SELECT 1", "'NULL'\nNULL\n1")]
    [DataRow("SELECT 1 AS p UNION SELECT 2 AS q", "'p'\n1\n2")]
    [DataRow("SELECT * FROM (SELECT 1 AS p UNION SELECT 2 AS q) WHERE p = 2", "'p'\n2")]
    [DataRow("SELECT a FROM e UNION SELECT a FROM e", "'a'")]
    [DataRow("SELECT a FROM e EXCEPT SELECT a FROM t", "'a'")]
    [DataRow("SELECT a FROM t EXCEPT SELECT a FROM e", "'a'\nNULL\n1.0\n2\n3")]
    [DataRow("SELECT a, count(*) FROM t GROUP BY a UNION ALL SELECT 'all', count(*) FROM t", "'a','count(*)'\nNULL,1\n1,3\n2,1\n3,1\n'all',6")]
    [DataRow("SELECT k FROM (SELECT CAST(1 AS TEXT) AS k UNION ALL SELECT CAST(2 AS INTEGER)) WHERE k = '2'", "'k'")]
    [DataRow("SELECT k FROM (SELECT CAST(1 AS INTEGER) AS k UNION ALL SELECT CAST('2' AS TEXT)) WHERE k = '2'", "'k'\n'2'")]
    [DataRow("SELECT k FROM (SELECT 1 AS k UNION ALL SELECT CAST(2 AS INTEGER)) WHERE k = '2'", "'k'\n2")]
    [DataRow("SELECT k FROM (SELECT CAST(1 AS REAL) AS k UNION ALL SELECT CAST(2 AS INTEGER)) WHERE k = '2'", "'k'\n2")]
    [DataRow("SELECT k FROM (SELECT CAST(1 AS TEXT) AS k UNION ALL SELECT CAST(2 AS TEXT)) WHERE k = 2", "'k'\n'2'")]
    [DataRow("SELECT k FROM (SELECT y AS k FROM u UNION SELECT 'B') WHERE k = 'b'", "'k'\n'b'")]
    [DataRow("SELECT k FROM (SELECT 'B' AS k UNION SELECT x FROM u) WHERE k = 'b'", "'k'")]
    public void Run_CompoundOperator_ReturnsTheShellsRows(string sql, string expected)
    {
        string result = Show(sql);

        Assert.AreEqual(expected, result);
    }
}
