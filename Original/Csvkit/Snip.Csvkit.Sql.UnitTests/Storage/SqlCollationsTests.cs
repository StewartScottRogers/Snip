using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Storage;

/// <summary>
/// The built-in collating functions BINARY, NOCASE and RTRIM: <c>datatype3.html</c> section 7 ("Collating Sequences")
/// and section 7.2 ("Collation Sequence Examples"), SQLite 3.50.4 documentation. Rows marked observed come from the
/// sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlCollationsTests
{
    [TestMethod]
    [DataRow("abc", "abc", 0)]
    [DataRow("abc", "abc ", -1, DisplayName = "7.2: a = b is false under BINARY for 'abc' and 'abc '")]
    [DataRow("A", "_", -1, DisplayName = "Observed: 'A' < '_' (0x41 < 0x5F)")]
    [DataRow("abc", "ABC", 1)]
    [DataRow("\u00e9", "z", 1, DisplayName = "Observed: 'é' > 'z', by UTF-8 bytes")]
    [DataRow("\ufffd", "\U0001F600", -1, DisplayName = "Observed: U+FFFD < U+1F600 by UTF-8 bytes, though UTF-16 order is the reverse")]
    [DataRow("ab\0c", "ab", 1, DisplayName = "Observed: BINARY does not stop at U+0000")]
    [DataRow("ab\0x", "ab\0y", -1, DisplayName = "Observed: 'ab' || char(0) || 'x' = 'ab' || char(0) || 'y' is false under BINARY")]
    public void Binary_ComparesUtf8BytesAsMemcmp(string left, string right, int expected)
    {
        Assert.AreEqual(expected, Math.Sign(SqlCollations.Binary.Compare(left, right)));
        Assert.AreEqual(-expected, Math.Sign(SqlCollations.Binary.Compare(right, left)));
    }

    [TestMethod]
    [DataRow("abc", "ABC", 0, DisplayName = "7.2: d = a under NOCASE matches 'ABC' and 'Abc'")]
    [DataRow("Abc", "abc", 0)]
    [DataRow("A", "_", 1, DisplayName = "Observed: 'A' < '_' is false under NOCASE: A folds to 0x61")]
    [DataRow("[", "Z", -1, DisplayName = "Observed: '[' > 'Z' is false under NOCASE")]
    [DataRow("[", "z", -1, DisplayName = "Observed: '[' < 'z' under NOCASE")]
    [DataRow("\u00c9", "\u00e9", -1, DisplayName = "Observed: 'É' = 'é' is false: only ASCII folds")]
    [DataRow("ab\0x", "AB\0y", 0, DisplayName = "7 and observed: U+0000 ends the comparison")]
    [DataRow("ab\0x", "ab\0yy", -1, DisplayName = "Observed: after U+0000 the shorter string sorts first")]
    [DataRow("ab\0c", "ab", 1, DisplayName = "Observed: 'ab' || char(0) || 'c' > 'ab' under NOCASE")]
    [DataRow("abc", "abd", -1)]
    public void NoCase_FoldsAsciiAndStopsAtNul(string left, string right, int expected)
    {
        Assert.AreEqual(expected, Math.Sign(SqlCollations.NoCase.Compare(left, right)));
        Assert.AreEqual(-expected, Math.Sign(SqlCollations.NoCase.Compare(right, left)));
    }

    [TestMethod]
    [DataRow("abc", "abc  ", 0, DisplayName = "7.2: a = b COLLATE RTRIM matches 'abc' and 'abc '")]
    [DataRow("a ", "a", 0, DisplayName = "Observed: 'a ' = 'a' under RTRIM")]
    [DataRow("abc", "abc \t", -1, DisplayName = "Observed: a tab is not trimmed")]
    [DataRow("a  b", "a b", -1, DisplayName = "Observed: inner spaces still count")]
    [DataRow("ABC", "abc", -1, DisplayName = "7.2: RTRIM is case sensitive, so 'ABC' sorts first")]
    public void Rtrim_IgnoresTrailingSpaces(string left, string right, int expected)
    {
        Assert.AreEqual(expected, Math.Sign(SqlCollations.Rtrim.Compare(left, right)));
        Assert.AreEqual(-expected, Math.Sign(SqlCollations.Rtrim.Compare(right, left)));
    }

    [TestMethod]
    public void Sort_Section72Column_C_UnderEachCollation()
    {
        // 7.2: c holds 'abc  ', 'abc', 'abc ', 'ABC' in rows 1 to 4; ORDER BY c, x gives 4 1 2 3 (RTRIM),
        // ORDER BY (c||''), x gives 4 2 3 1 (BINARY) and ORDER BY c COLLATE NOCASE, x gives 2 4 3 1.
        string[] c = ["abc  ", "abc", "abc ", "ABC"];

        Assert.AreEqual("4 1 2 3", SortedRows(c, SqlCollations.Rtrim));
        Assert.AreEqual("4 2 3 1", SortedRows(c, SqlCollations.Binary));
        Assert.AreEqual("2 4 3 1", SortedRows(c, SqlCollations.NoCase));
    }

    [TestMethod]
    [DataRow("BINARY")]
    [DataRow("NOCASE")]
    [DataRow("RTRIM")]
    public void Find_ABuiltInName_ReturnsIt(string name)
    {
        SqlCollation collation = SqlCollations.Find(name);

        Assert.AreEqual(name, collation.Name);
    }

    [TestMethod]
    [DataRow("Binary", "BINARY")]
    [DataRow("NoCase", "NOCASE")]
    [DataRow("rTrIm", "RTRIM")]
    public void Find_AnyAsciiCase_ReturnsIt(string name, string expected)
    {
        SqlCollation collation = SqlCollations.Find(name);

        Assert.AreEqual(expected, collation.Name, "Observed: COLLATE NoCase, rTrIm and Binary are accepted.");
    }

    [TestMethod]
    [DataRow("FoO", "no such collation sequence: FoO", DisplayName = "Observed: the name is reported as written")]
    [DataRow("n\u0131case", "no such collation sequence: n\u0131case", DisplayName = "A dotless i is not an ASCII i")]
    public void Find_AnUnknownName_ThrowsSqlitesError(string name, string message)
    {
        SqlException exception = Assert.ThrowsExactly<SqlException>(() => SqlCollations.Find(name));

        Assert.AreEqual(message, exception.Message);
    }

    [TestMethod]
    public void Find_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => SqlCollations.Find(null!));
    }

    [TestMethod]
    public void Compare_NullArgument_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => SqlCollations.Binary.Compare(null!, "a"));
        Assert.ThrowsExactly<ArgumentNullException>(() => SqlCollations.Binary.Compare("a", null!));
    }

    private static string SortedRows(string[] values, SqlCollation collation)
    {
        IEnumerable<int> rows = Enumerable.Range(1, values.Length)
            .OrderBy(row => values[row - 1], Comparer<string>.Create(collation.Compare))
            .ThenBy(row => row);
        return string.Join(' ', rows);
    }
}
