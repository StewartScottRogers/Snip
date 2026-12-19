using static Snip.Csvkit.Sql.UnitTests.Execution.Select.SelectQueries;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Select;

/// <summary>
/// ORDER BY: sqlite.org <c>lang_select.html</c> section 4 (ordinals, aliases, collations, NULLS FIRST and LAST), SQLite
/// 3.50.4 documentation. Rows marked observed come from the sqlite3 3.50.4 shell; equal rows keep their scan order, as
/// the shell showed for these.
/// </summary>
[TestClass]
public sealed class SqlOrderingTests
{
    [TestMethod]
    [DataRow("SELECT a,b FROM v ORDER BY a", "'a','b'\n1,'r'\n2,'q'\n3,'p'", DisplayName = "4: an expression")]
    [DataRow("SELECT a,b FROM v ORDER BY a DESC", "'a','b'\n3,'p'\n2,'q'\n1,'r'")]
    [DataRow("SELECT a,b FROM v ORDER BY 2", "'a','b'\n3,'p'\n2,'q'\n1,'r'", DisplayName = "4: an ordinal")]
    [DataRow("SELECT a,b FROM v ORDER BY +2", "'a','b'\n3,'p'\n2,'q'\n1,'r'", DisplayName = "A signed ordinal (observed)")]
    [DataRow("SELECT a,b FROM v ORDER BY - -2", "'a','b'\n3,'p'\n2,'q'\n1,'r'")]
    [DataRow("SELECT a,b FROM v ORDER BY 0x2", "'a','b'\n3,'p'\n2,'q'\n1,'r'", DisplayName = "A hexadecimal ordinal (observed)")]
    [DataRow("SELECT a,b FROM v ORDER BY 2 COLLATE nocase", "'a','b'\n3,'p'\n2,'q'\n1,'r'", DisplayName = "An ordinal past COLLATE (observed)")]
    [DataRow("SELECT a,b FROM v ORDER BY 1.0", "'a','b'\n3,'p'\n1,'r'\n2,'q'", DisplayName = "A REAL is a constant (observed)")]
    [DataRow("SELECT a,b FROM v ORDER BY '2'", "'a','b'\n3,'p'\n1,'r'\n2,'q'", DisplayName = "A string is a constant (observed)")]
    [DataRow("SELECT a,b FROM v ORDER BY 2147483648", "'a','b'\n3,'p'\n1,'r'\n2,'q'", DisplayName = "Past 2^31 - 1 is a constant (observed)")]
    [DataRow("SELECT a,b FROM v ORDER BY -2147483648", "'a','b'\n3,'p'\n1,'r'\n2,'q'")]
    [DataRow("SELECT a,b FROM v ORDER BY 0xffffffffffffffff", "'a','b'\n3,'p'\n1,'r'\n2,'q'")]
    [DataRow("SELECT a,b FROM v ORDER BY 9223372036854775808", "'a','b'\n3,'p'\n1,'r'\n2,'q'")]
    [DataRow("SELECT a,b FROM v ORDER BY ~1", "'a','b'\n3,'p'\n1,'r'\n2,'q'", DisplayName = "Another unary operator is a constant (observed)")]
    [DataRow("SELECT a,b FROM v ORDER BY NOT 1", "'a','b'\n3,'p'\n1,'r'\n2,'q'")]
    [DataRow("SELECT b AS a FROM v ORDER BY a", "'a'\n'p'\n'q'\n'r'", DisplayName = "4: an alias before a FROM column")]
    [DataRow("SELECT b AS a, a AS b FROM v ORDER BY b", "'a','b'\n'r',1\n'q',2\n'p',3")]
    [DataRow("SELECT b AS a FROM v ORDER BY a COLLATE nocase", "'a'\n'p'\n'q'\n'r'", DisplayName = "An alias past COLLATE (observed)")]
    [DataRow("SELECT b AS a FROM v ORDER BY a || ''", "'a'\n'r'\n'q'\n'p'", DisplayName = "In an expression, a FROM column first (observed)")]
    [DataRow("SELECT b AS q, a FROM v ORDER BY q || ''", "'q','a'\n'p',3\n'q',2\n'r',1", DisplayName = "Then an alias (observed)")]
    [DataRow("SELECT a AS x, b AS x FROM v ORDER BY x", "'x','x'\n1,'r'\n2,'q'\n3,'p'", DisplayName = "The first of two aliases (observed)")]
    [DataRow("SELECT a AS b FROM t, u ORDER BY b", "'b'\nNULL\nNULL\nNULL\n1\n1\n1\n2\n2\n2", DisplayName = "An alias, though the FROM name is ambiguous (observed)")]
    [DataRow("SELECT a+1 AS x FROM t ORDER BY x DESC", "'x'\n3\n2\nNULL")]
    [DataRow("SELECT a, b FROM v ORDER BY b DESC, 1", "'a','b'\n1,'r'\n2,'q'\n3,'p'", DisplayName = "4: several terms")]
    [DataRow("SELECT i, s FROM n ORDER BY s, i DESC", "'i','s'\n4,NULL\n3,'a'\n2,'A'\n1,'b'\nNULL,'B'")]
    public void Plan_Term_SortsAsSqlite(string sql, string expected)
    {
        string result = Show(sql);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("SELECT s FROM n ORDER BY s", "'s'\nNULL\n'A'\n'a'\n'b'\n'B'", DisplayName = "The column's collation; equal rows keep their order")]
    [DataRow("SELECT s FROM n ORDER BY 1", "'s'\nNULL\n'A'\n'a'\n'b'\n'B'")]
    [DataRow("SELECT s AS q FROM n ORDER BY q", "'q'\nNULL\n'A'\n'a'\n'b'\n'B'")]
    [DataRow("SELECT s FROM n ORDER BY s COLLATE binary", "'s'\nNULL\n'A'\n'B'\n'a'\n'b'", DisplayName = "The term's COLLATE")]
    [DataRow("SELECT s FROM n ORDER BY +s", "'s'\nNULL\n'A'\n'a'\n'b'\n'B'", DisplayName = "Unary + keeps the column's")]
    [DataRow("SELECT s || '' AS q FROM n ORDER BY q", "'q'\nNULL\n'A'\n'B'\n'a'\n'b'", DisplayName = "An expression's is BINARY")]
    [DataRow("SELECT s || '' AS q FROM n ORDER BY 1", "'q'\nNULL\n'A'\n'B'\n'a'\n'b'")]
    [DataRow("SELECT k FROM (SELECT s COLLATE binary AS k FROM n) ORDER BY k", "'k'\nNULL\n'A'\n'B'\n'a'\n'b'", DisplayName = "A subquery column keeps its COLLATE")]
    [DataRow("SELECT s FROM n ORDER BY s DESC", "'s'\n'b'\n'B'\n'A'\n'a'\nNULL", DisplayName = "4: NULLs last descending")]
    [DataRow("SELECT s FROM n ORDER BY s NULLS LAST", "'s'\n'A'\n'a'\n'b'\n'B'\nNULL")]
    [DataRow("SELECT s FROM n ORDER BY s DESC NULLS FIRST", "'s'\nNULL\n'b'\n'B'\n'A'\n'a'")]
    [DataRow("SELECT s FROM n ORDER BY s ASC NULLS FIRST", "'s'\nNULL\n'A'\n'a'\n'b'\n'B'")]
    [DataRow("SELECT s FROM n ORDER BY s DESC NULLS LAST", "'s'\n'b'\n'B'\n'A'\n'a'\nNULL")]
    public void Plan_Term_UsesItsCollationAndNullsOrder(string sql, string expected)
    {
        string result = Show(sql);

        Assert.AreEqual(expected, result, "Observed, sqlite3 3.50.4.");
    }

    [TestMethod]
    [DataRow("SELECT a FROM t ORDER BY 3", "1st ORDER BY term out of range - should be between 1 and 1")]
    [DataRow("SELECT a FROM t ORDER BY 0", "1st ORDER BY term out of range - should be between 1 and 1")]
    [DataRow("SELECT a FROM t ORDER BY -1", "1st ORDER BY term out of range - should be between 1 and 1")]
    [DataRow("SELECT a, b FROM v ORDER BY -(1)", "1st ORDER BY term out of range - should be between 1 and 2")]
    [DataRow("SELECT a,b FROM v ORDER BY 2147483647", "1st ORDER BY term out of range - should be between 1 and 2")]
    [DataRow("SELECT a,b FROM v ORDER BY 0x7fffffff", "1st ORDER BY term out of range - should be between 1 and 2")]
    [DataRow("SELECT a,b FROM v ORDER BY + -2", "1st ORDER BY term out of range - should be between 1 and 2")]
    [DataRow("SELECT a,b,a,b,a,b,a,b,a,b,a,b FROM v ORDER BY 1,2,3,4,5,6,7,8,9,10,11,12,13", "13th ORDER BY term out of range - should be between 1 and 12")]
    [DataRow("SELECT a FROM v ORDER BY 1,1,1,1,1,1,1,1,1,1,9", "11th ORDER BY term out of range - should be between 1 and 1")]
    [DataRow("SELECT a,b FROM v ORDER BY 1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,9", "22nd ORDER BY term out of range - should be between 1 and 2")]
    [DataRow("SELECT a FROM v ORDER BY y, z", "no such column: y")]
    [DataRow("SELECT a FROM t ORDER BY a COLLATE foo", "no such collation sequence: foo")]
    [DataRow("SELECT a AS x FROM t ORDER BY t.x", "no such column: t.x", DisplayName = "An alias is never qualified")]
    public void Plan_BadTerm_IsSqliteError(string sql, string expected)
    {
        string message = ErrorOf(sql);

        Assert.AreEqual(expected, message, "Observed, sqlite3 3.50.4.");
    }
}
