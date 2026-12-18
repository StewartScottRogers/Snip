using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Storage;

/// <summary>
/// SQLite's order of values: <c>datatype3.html</c> section 4.1 ("Sort Order") and section 6 ("Sorting, Grouping and
/// Compound SELECTs"), SQLite 3.50.4 documentation. Rows marked observed come from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlValueComparerTests
{
    [TestMethod]
    [DataRow("NULL", "-1", DisplayName = "4.1: NULL is less than any other value")]
    [DataRow("NULL", "x''", DisplayName = "4.1: NULL is less than an empty BLOB")]
    [DataRow("1E+300", "''", DisplayName = "4.1: an INTEGER or REAL is less than any TEXT")]
    [DataRow("9223372036854775807", "x''", DisplayName = "4.1: an INTEGER is less than any BLOB")]
    [DataRow("'z'", "x'00'", DisplayName = "4.1: a TEXT value is less than a BLOB value")]
    [DataRow("3", "3.5", DisplayName = "4.1: INTEGER and REAL compare numerically")]
    [DataRow("2.5", "3", DisplayName = "4.1: REAL and INTEGER compare numerically")]
    [DataRow("-1", "2", DisplayName = "4.1: two INTEGERs compare numerically")]
    [DataRow("-1.5", "-1.25", DisplayName = "4.1: two REALs compare numerically")]
    [DataRow("'B'", "'a'", DisplayName = "4.1: two TEXT values compare by the collation, BINARY here")]
    [DataRow("x''", "x'00'", DisplayName = "4.1: BLOBs compare by memcmp(); a prefix sorts first")]
    [DataRow("x'0102'", "x'010203'", DisplayName = "Observed: x'0102' < x'010203'")]
    [DataRow("x'0101'", "x'02'", DisplayName = "Observed: x'02' > x'0101'")]
    [DataRow("9223372036854775807", "9.2233720368547758E+18", DisplayName = "Observed: 9223372036854775807 < 9223372036854775807.0, exactly")]
    [DataRow("9007199254740992.0", "9007199254740993", DisplayName = "Observed: 9007199254740993 > 9007199254740992.0, exactly")]
    [DataRow("-1E+300", "-9223372036854775808", DisplayName = "A REAL below every INTEGER")]
    [DataRow("-9.2233720368547758E+18", "-9223372036854775807", DisplayName = "An integer above -2^63 against -2^63, which it rounds to as a double")]
    public void Compare_LesserThenGreater_OrdersAsSqlite(string lesser, string greater)
    {
        SqlValue left = StoredValues.Literal(lesser);
        SqlValue right = StoredValues.Literal(greater);

        Assert.AreEqual(-1, SqlValueComparer.Binary.Compare(left, right));
        Assert.AreEqual(1, SqlValueComparer.Binary.Compare(right, left));
    }

    [TestMethod]
    [DataRow("NULL", "NULL", DisplayName = "6: NULLs sort together")]
    [DataRow("1", "1.0", DisplayName = "6: INTEGER and REAL are equal when numerically equal; observed 1 = 1.0")]
    [DataRow("-9223372036854775808", "-9.2233720368547758E+18", DisplayName = "Observed: -9223372036854775808 = -9223372036854775808.0")]
    [DataRow("'abc'", "'abc'")]
    [DataRow("x'0500'", "x'0500'")]
    public void Compare_EqualValues_IsZero(string left, string right)
    {
        int order = SqlValueComparer.Binary.Compare(StoredValues.Literal(left), StoredValues.Literal(right));

        Assert.AreEqual(0, order);
    }

    [TestMethod]
    public void Sort_MixedStorageClasses_IsSection6Order()
    {
        string[] literals = ["NULL", "3", "2.5", "'b'", "'B'", "'a'", "x'00'", "x''", "''", "NULL", "-1"];
        List<SqlValue> values = [.. literals.Select(StoredValues.Literal)];

        values.Sort(SqlValueComparer.Binary);

        string[] sorted = [.. values.Select(StoredValues.Describe)];
        string[] expected = ["null", "null", "integer:-1", "real:2.5", "integer:3", "text:", "text:B", "text:a", "text:b", "blob:X''", "blob:X'00'"];
        CollectionAssert.AreEqual(expected, sorted, "Observed: ORDER BY x over the same rows.");
    }

    [TestMethod]
    public void Compare_TextUnderNoCase_UsesTheCollation()
    {
        SqlValueComparer comparer = new(SqlCollations.NoCase);

        int order = comparer.Compare(SqlValue.FromText("b"), SqlValue.FromText("B"));

        Assert.AreEqual(0, order, "Observed: ORDER BY x COLLATE NOCASE puts 'b' and 'B' together.");
        Assert.AreSame(SqlCollations.NoCase, comparer.Collation);
    }

    [TestMethod]
    public void Constructor_NullCollation_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new SqlValueComparer(null!));
    }

    [TestMethod]
    public void Compare_NullArgument_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => SqlValueComparer.Binary.Compare(null, SqlValue.Null));
        Assert.ThrowsExactly<ArgumentNullException>(() => SqlValueComparer.Binary.Compare(SqlValue.Null, null));
    }
}
