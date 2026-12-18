using static Snip.Csvkit.Sql.UnitTests.Execution.Select.SelectQueries;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Select;

/// <summary>
/// FROM clauses: sqlite.org <c>lang_select.html</c> section 2.2 (join operators, ON, USING, NATURAL), SQLite 3.50.4
/// documentation. Expected rows are the sqlite3 3.50.4 shell's (<see cref="SelectQueries"/>); row order without ORDER
/// BY is unspecified in SQLite, and these pin the order the shell gives, a nested loop in the order written, which
/// csvsql's output shows (observed).
/// </summary>
[TestClass]
public sealed class SqlFromCompilerTests
{
    [TestMethod]
    [DataRow("SELECT * FROM t", "'a','b'\n1,'x'\n2,'y'\nNULL,'z'", DisplayName = "A table, in scan order (observed)")]
    [DataRow("SELECT * FROM main.t", "'a','b'\n1,'x'\n2,'y'\nNULL,'z'", DisplayName = "A schema-qualified table")]
    [DataRow("SELECT * FROM T AS x", "'a','b'\n1,'x'\n2,'y'\nNULL,'z'", DisplayName = "Names ignore ASCII case")]
    [DataRow("SELECT * FROM e", "'a'", DisplayName = "An empty table")]
    [DataRow("SELECT * FROM (SELECT b, a FROM t WHERE a > 1)", "'b','a'\n'y',2", DisplayName = "A subquery")]
    [DataRow("SELECT x.a FROM (SELECT a FROM t) AS x", "'a'\n1\n2\nNULL", DisplayName = "An aliased subquery")]
    [DataRow("SELECT * FROM (VALUES (1,2),(3,4))", "'column1','column2'\n1,2\n3,4", DisplayName = "6: a VALUES subquery")]
    public void Compile_Source_ReadsItsRows(string sql, string expected)
    {
        string result = Show(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("SELECT * FROM t JOIN u", "'a','b','b','c'\n1,'x','x',1.5\n1,'x','y',2.5\n1,'x','w',3.5\n2,'y','x',1.5\n2,'y','y',2.5\n2,'y','w',3.5\nNULL,'z','x',1.5\nNULL,'z','y',2.5\nNULL,'z','w',3.5", DisplayName = "2.2: a join without a condition is every pair")]
    [DataRow("SELECT * FROM t CROSS JOIN u WHERE c > 3", "'a','b','b','c'\n1,'x','w',3.5\n2,'y','w',3.5\nNULL,'z','w',3.5", DisplayName = "2.2: CROSS JOIN")]
    [DataRow("SELECT * FROM t, u ON t.b = u.b", "'a','b','b','c'\n1,'x','x',1.5\n2,'y','y',2.5", DisplayName = "A comma join with ON (observed)")]
    [DataRow("SELECT * FROM t CROSS JOIN u ON t.b = u.b", "'a','b','b','c'\n1,'x','x',1.5\n2,'y','y',2.5")]
    [DataRow("SELECT * FROM t LEFT JOIN u ON t.b=u.b", "'a','b','b','c'\n1,'x','x',1.5\n2,'y','y',2.5\nNULL,'z',NULL,NULL", DisplayName = "2.2: LEFT JOIN pads with NULLs")]
    [DataRow("SELECT x.a, y.a FROM t AS x LEFT JOIN t AS y ON y.a = x.a + 1", "'a','a'\n1,2\n2,NULL\nNULL,NULL")]
    [DataRow("SELECT * FROM t RIGHT JOIN u ON t.b=u.b", "'a','b','b','c'\n1,'x','x',1.5\n2,'y','y',2.5\nNULL,NULL,'w',3.5", DisplayName = "RIGHT JOIN: unmatched right rows last (observed)")]
    [DataRow("SELECT * FROM t FULL JOIN u ON t.b=u.b", "'a','b','b','c'\n1,'x','x',1.5\n2,'y','y',2.5\nNULL,'z',NULL,NULL\nNULL,NULL,'w',3.5", DisplayName = "FULL JOIN (observed)")]
    [DataRow("SELECT a FROM t JOIN u ON y", "no such column: y")]
    public void Compile_JoinWithOn_PairsTheRowsItHoldsFor(string sql, string expected)
    {
        string result = expected.StartsWith('\'') ? Show(sql) : ErrorOf(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("SELECT * FROM t JOIN u USING (b)", "'a','b','c'\n1,'x',1.5\n2,'y',2.5", DisplayName = "2.2: USING shows the column once")]
    [DataRow("SELECT * FROM t JOIN u USING (B)", "'a','b','c'\n1,'x',1.5\n2,'y',2.5", DisplayName = "A USING name ignores case")]
    [DataRow("SELECT * FROM t JOIN u USING (b, b)", "'a','b','c'\n1,'x',1.5\n2,'y',2.5", DisplayName = "A repeated USING name (observed)")]
    [DataRow("SELECT * FROM t, u USING (b)", "'a','b','c'\n1,'x',1.5\n2,'y',2.5")]
    [DataRow("SELECT * FROM t LEFT JOIN u USING (b)", "'a','b','c'\n1,'x',1.5\n2,'y',2.5\nNULL,'z',NULL")]
    [DataRow("SELECT t.b, u.b, b FROM t LEFT JOIN u USING(b)", "'b','b','b'\n'x','x','x'\n'y','y','y'\n'z',NULL,'z'", DisplayName = "A qualified name reaches either side")]
    [DataRow("SELECT * FROM t RIGHT JOIN u USING (b)", "'a','b','c'\n1,'x',1.5\n2,'y',2.5\nNULL,'w',3.5", DisplayName = "RIGHT JOIN USING shows the right's value (observed)")]
    [DataRow("SELECT b, t.b, u.b FROM t FULL JOIN u USING (b)", "'b','b','b'\n'x','x','x'\n'y','y','y'\n'z','z',NULL\n'w',NULL,'w'", DisplayName = "FULL JOIN USING (observed)")]
    [DataRow("SELECT * FROM t AS x JOIN t AS y USING (a) JOIN t AS z USING (a)", "'a','b','b','b'\n1,'x','x','x'\n2,'y','y','y'", DisplayName = "A chain of USING joins")]
    [DataRow("SELECT * FROM t AS x JOIN t AS y USING (b) JOIN u USING (b)", "'a','b','a','c'\n1,'x',1,1.5\n2,'y',2,2.5")]
    [DataRow("SELECT * FROM t AS x, t AS y JOIN u USING (b)", "'a','b','a','b','c'\n1,'x',1,'x',1.5\n1,'x',2,'y',1.5\n1,'x',NULL,'z',1.5\n2,'y',1,'x',2.5\n2,'y',2,'y',2.5\n2,'y',NULL,'z',2.5", DisplayName = "USING takes the leftmost left column (observed)")]
    public void Compile_JoinUsing_MergesTheColumns(string sql, string expected)
    {
        string result = Show(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("SELECT * FROM t NATURAL JOIN u", "'a','b','c'\n1,'x',1.5\n2,'y',2.5", DisplayName = "2.2: NATURAL joins on the shared names")]
    [DataRow("SELECT * FROM t NATURAL LEFT JOIN u", "'a','b','c'\n1,'x',1.5\n2,'y',2.5\nNULL,'z',NULL")]
    [DataRow("SELECT * FROM t AS x NATURAL JOIN t AS y", "'a','b'\n1,'x'\n2,'y'", DisplayName = "Every shared name; a NULL matches nothing")]
    [DataRow("SELECT * FROM v NATURAL JOIN t", "'a','b'", DisplayName = "No pair agrees on every shared name")]
    [DataRow("SELECT * FROM t AS x NATURAL JOIN (SELECT 5 AS q) y", "'a','b','q'\n1,'x',5\n2,'y',5\nNULL,'z',5", DisplayName = "No shared name: every pair (observed)")]
    [DataRow("SELECT * FROM t AS x, t AS y NATURAL JOIN u", "'a','b','a','b','c'\n1,'x',1,'x',1.5\n1,'x',2,'y',1.5\n1,'x',NULL,'z',1.5\n2,'y',1,'x',2.5\n2,'y',2,'y',2.5\n2,'y',NULL,'z',2.5")]
    public void Compile_NaturalJoin_UsesEverySharedName(string sql, string expected)
    {
        string result = Show(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("SELECT * FROM nope", "no such table: nope", DisplayName = "lang_select: an unknown table")]
    [DataRow("SELECT * FROM main.nope", "no such table: main.nope")]
    [DataRow("SELECT * FROM temp.t", "no such table: temp.t", DisplayName = "The schema as written (observed)")]
    [DataRow("SELECT x FROM nope JOIN u ON y", "no such table: nope", DisplayName = "Before any name (observed)")]
    [DataRow("SELECT * FROM foo(1)", "no such table: foo", DisplayName = "No table-valued function is built in (observed for an unknown one)")]
    [DataRow("SELECT * FROM main.foo(1)", "no such table: main.foo")]
    [DataRow("SELECT * FROM (SELECT * FROM nope)", "no such table: nope")]
    [DataRow("SELECT * FROM t NATURAL JOIN u ON t.b=u.b", "a NATURAL join may not have an ON or USING clause", DisplayName = "NATURAL with ON (observed)")]
    [DataRow("SELECT * FROM t NATURAL JOIN u USING (b)", "a NATURAL join may not have an ON or USING clause")]
    [DataRow("SELECT x FROM t NATURAL JOIN nope ON 1", "no such table: nope", DisplayName = "The right side is found first (observed)")]
    [DataRow("SELECT a FROM t JOIN u USING (q)", "cannot join using column q - column not present in both tables", DisplayName = "USING a name one side lacks (observed)")]
    [DataRow("SELECT a FROM t JOIN u USING (a)", "cannot join using column a - column not present in both tables")]
    [DataRow("SELECT x FROM t JOIN u USING (q)", "cannot join using column q - column not present in both tables", DisplayName = "Before the result columns (observed)")]
    public void Compile_BadSource_IsSqliteError(string sql, string expected)
    {
        string message = ErrorOf(sql);

        Assert.AreEqual(expected, message);
    }

    [TestMethod]
    [DataRow("SELECT x.b FROM (t JOIN u ON t.b=u.b) AS x", "'b'\n'x'\n'y'", DisplayName = "x.b resolves, as in SQLite")]
    [DataRow("SELECT x.* FROM (t JOIN u ON t.b=u.b) AS x", "'a','b','b:1','c'\n1,'x','x',1.5\n2,'y','y',2.5", DisplayName = "SQLite: no such table: x")]
    [DataRow("SELECT * FROM (t JOIN u USING(b)) AS x", "'a','b','c'\n1,'x',1.5\n2,'y',2.5", DisplayName = "SQLite: columns b, a, c")]
    public void Compile_AliasedParenthesizedJoin_ReadsAsASubquery(string sql, string expected)
    {
        string result = Show(sql);

        Assert.AreEqual(expected, result, "The parser stores (join) AS x as (SELECT * FROM join) AS x; see Execution/README.md.");
    }

    [TestMethod]
    public void Compile_AliasedParenthesizedJoin_HidesTheInnerTables()
    {
        string message = ErrorOf("SELECT t.b FROM (t JOIN u ON t.b=u.b) AS x");

        Assert.AreEqual("no such column: t.b", message, "SQLite resolves t.b here; see Execution/README.md.");
    }

    [TestMethod]
    public void Compile_ParenthesizedJoinOnTheRight_JoinsItsRows()
    {
        string result = Show("SELECT t.a, u.c, v.b FROM t JOIN (u JOIN v ON u.b = 'x' AND v.a = 1) ON t.b = u.b");

        Assert.AreEqual("'a','c','b'\n1,1.5,'r'", result);
    }
}
