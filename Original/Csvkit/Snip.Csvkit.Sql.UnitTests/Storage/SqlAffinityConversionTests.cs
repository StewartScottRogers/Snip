using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Storage;

/// <summary>
/// The conversion applied on storing a value in a column of each affinity: <c>datatype3.html</c> section 3 ("Type
/// Affinity") and section 3.4 ("Column Affinity Behavior Example"), SQLite 3.50.4 documentation. Rows marked observed
/// come from the sqlite3 3.50.4 shell: <c>INSERT</c> into <c>t(t TEXT, nu NUMERIC, i INTEGER, r REAL, b BLOB)</c>, then
/// <c>SELECT typeof(x) || ':' || x</c>.
/// </summary>
[TestClass]
public sealed class SqlAffinityConversionTests
{
    [TestMethod]
    [DataRow("'500.0'", "text:500.0", "integer:500", "integer:500", "real:500.0", "text:500.0", DisplayName = "3.4: '500.0' is stored as TEXT, INTEGER, INTEGER, REAL, TEXT")]
    [DataRow("500.0", "text:500.0", "integer:500", "integer:500", "real:500.0", "real:500.0", DisplayName = "3.4: 500.0 is stored as TEXT, INTEGER, INTEGER, REAL, REAL")]
    [DataRow("500", "text:500", "integer:500", "integer:500", "real:500.0", "integer:500", DisplayName = "3.4: 500 is stored as TEXT, INTEGER, INTEGER, REAL, INTEGER")]
    [DataRow("x'0500'", "blob:X'0500'", "blob:X'0500'", "blob:X'0500'", "blob:X'0500'", "blob:X'0500'", DisplayName = "3.4: BLOBs are always stored as BLOBs")]
    [DataRow("NULL", "null", "null", "null", "null", "null", DisplayName = "3.4: NULLs are unaffected by affinity")]
    [DataRow("'3.0e+5'", "text:3.0e+5", "integer:300000", "integer:300000", "real:300000.0", "text:3.0e+5", DisplayName = "3: '3.0e+5' is stored in a NUMERIC column as the integer 300000")]
    [DataRow("'9223372036854775808'", "text:9223372036854775808", "real:9.22337203685478e+18", "real:9.22337203685478e+18", "real:9.22337203685478e+18", "text:9223372036854775808", DisplayName = "3: an integer literal too large for 64 bits is converted to REAL")]
    [DataRow("'0x10'", "text:0x10", "text:0x10", "text:0x10", "text:0x10", "text:0x10", DisplayName = "3: hexadecimal integer literals are not well-formed and are stored as TEXT")]
    [DataRow("'12abc'", "text:12abc", "text:12abc", "text:12abc", "text:12abc", "text:12abc", DisplayName = "3: text that is not a well-formed literal is stored as TEXT")]
    [DataRow("' 12 '", "text: 12 ", "integer:12", "integer:12", "real:12.0", "text: 12 ", DisplayName = "Observed: white space around a number is allowed")]
    [DataRow("'\t\v12\f\r\n'", "text:\t\v12\f\r\n", "integer:12", "integer:12", "real:12.0", "text:\t\v12\f\r\n", DisplayName = "Observed: tab, vertical tab, form feed, carriage return and line feed are white space")]
    [DataRow("'12 x'", "text:12 x", "text:12 x", "text:12 x", "text:12 x", "text:12 x", DisplayName = "Observed: trailing text keeps it TEXT")]
    [DataRow("' '", "text: ", "text: ", "text: ", "text: ", "text: ", DisplayName = "Observed: white space alone stays TEXT")]
    [DataRow("''", "text:", "text:", "text:", "text:", "text:", DisplayName = "Observed: empty text stays TEXT")]
    [DataRow("'-9223372036854775808'", "text:-9223372036854775808", "integer:-9223372036854775808", "integer:-9223372036854775808", "real:-9.22337203685478e+18", "text:-9223372036854775808", DisplayName = "Observed: the least 64-bit integer fits")]
    [DataRow("'.5'", "text:.5", "real:0.5", "real:0.5", "real:0.5", "text:.5", DisplayName = "Observed: a fraction alone is a real literal")]
    [DataRow("'5.'", "text:5.", "integer:5", "integer:5", "real:5.0", "text:5.", DisplayName = "Observed: a point with no fraction is a real literal")]
    [DataRow("'+7'", "text:+7", "integer:7", "integer:7", "real:7.0", "text:+7", DisplayName = "Observed: a leading plus sign is allowed")]
    [DataRow("'- 5'", "text:- 5", "text:- 5", "text:- 5", "text:- 5", "text:- 5", DisplayName = "Observed: no space after the sign")]
    [DataRow("'1_000'", "text:1_000", "text:1_000", "text:1_000", "text:1_000", "text:1_000", DisplayName = "Observed: digit separators are not well-formed here")]
    [DataRow("'1e'", "text:1e", "text:1e", "text:1e", "text:1e", "text:1e", DisplayName = "Observed: an exponent needs digits")]
    [DataRow("'0.5e'", "text:0.5e", "text:0.5e", "text:0.5e", "text:0.5e", "text:0.5e", DisplayName = "Observed: a real with an empty exponent stays TEXT")]
    [DataRow("'1e5.0'", "text:1e5.0", "text:1e5.0", "text:1e5.0", "text:1e5.0", "text:1e5.0", DisplayName = "Observed: nothing may follow the exponent")]
    [DataRow("'.'", "text:.", "text:.", "text:.", "text:.", "text:.", DisplayName = "Observed: a point alone stays TEXT")]
    [DataRow("'+.5e-1'", "text:+.5e-1", "real:0.05", "real:0.05", "real:0.05", "text:+.5e-1", DisplayName = "Observed: sign, fraction and signed exponent")]
    [DataRow("'1E+5'", "text:1E+5", "integer:100000", "integer:100000", "real:100000.0", "text:1E+5", DisplayName = "Observed: an upper case exponent")]
    [DataRow("'00012'", "text:00012", "integer:12", "integer:12", "real:12.0", "text:00012", DisplayName = "Observed: leading zeros are allowed")]
    [DataRow("'-0.0'", "text:-0.0", "integer:0", "integer:0", "real:0.0", "text:-0.0", DisplayName = "Observed: negative zero text is the integer 0")]
    [DataRow("'1e400'", "text:1e400", "real:Inf", "real:Inf", "real:Inf", "text:1e400", DisplayName = "Observed: an overflowing exponent is infinity")]
    [DataRow("'1e-400'", "text:1e-400", "integer:0", "integer:0", "real:0.0", "text:1e-400", DisplayName = "Observed: an underflowing exponent is 0")]
    [DataRow("'99999999999999999999'", "text:99999999999999999999", "real:1.0e+20", "real:1.0e+20", "real:1.0e+20", "text:99999999999999999999", DisplayName = "Observed: a 20-digit integer is REAL")]
    [DataRow("'123456789012345678.0'", "text:123456789012345678.0", "integer:123456789012345680", "integer:123456789012345680", "real:1.23456789012346e+17", "text:123456789012345678.0", DisplayName = "Observed: a whole real literal becomes the integer of its double")]
    [DataRow("'1.5\u00a0'", "text:1.5\u00a0", "text:1.5\u00a0", "text:1.5\u00a0", "text:1.5\u00a0", "text:1.5\u00a0", DisplayName = "Observed: a no-break space is not white space")]
    [DataRow("0.1", "text:0.1", "real:0.1", "real:0.1", "real:0.1", "real:0.1", DisplayName = "Observed: a REAL with a fraction stays REAL")]
    [DataRow("1E+20", "text:1.0e+20", "real:1.0e+20", "real:1.0e+20", "real:1.0e+20", "real:1.0e+20", DisplayName = "Observed: a whole REAL beyond 64 bits stays REAL")]
    [DataRow("1E+16", "text:1.0e+16", "integer:10000000000000000", "integer:10000000000000000", "real:1.0e+16", "real:1.0e+16", DisplayName = "Observed: a whole REAL within 64 bits becomes INTEGER")]
    [DataRow("-0.0", "text:0.0", "integer:0", "integer:0", "real:0.0", "real:0.0", DisplayName = "Observed: negative zero")]
    [DataRow("-9.2233720368547758E+18", "text:-9.22337203685478e+18", "real:-9.22337203685478e+18", "real:-9.22337203685478e+18", "real:-9.22337203685478e+18", "real:-9.22337203685478e+18", DisplayName = "Observed: -2^63 as a REAL stays REAL")]
    [DataRow("9.2233720368547748E+18", "text:9.22337203685477e+18", "integer:9223372036854774784", "integer:9223372036854774784", "real:9.22337203685477e+18", "real:9.22337203685477e+18", DisplayName = "Observed: the largest whole double below 2^63 becomes INTEGER")]
    [DataRow("9223372036854775807", "text:9223372036854775807", "integer:9223372036854775807", "integer:9223372036854775807", "real:9.22337203685478e+18", "integer:9223372036854775807", DisplayName = "Observed: REAL affinity forces an integer to floating point")]
    public void Apply_EachColumnAffinity_StoresAsSqliteDoes(string literal, string text, string numeric, string integer, string real, string blob)
    {
        SqlValue value = StoredValues.Literal(literal);

        string[] stored =
        [
            StoredValues.Describe(SqlAffinityConversion.Apply(value, SqlAffinity.Text)),
            StoredValues.Describe(SqlAffinityConversion.Apply(value, SqlAffinity.Numeric)),
            StoredValues.Describe(SqlAffinityConversion.Apply(value, SqlAffinity.Integer)),
            StoredValues.Describe(SqlAffinityConversion.Apply(value, SqlAffinity.Real)),
            StoredValues.Describe(SqlAffinityConversion.Apply(value, SqlAffinity.Blob)),
        ];

        CollectionAssert.AreEqual(new[] { text, numeric, integer, real, blob }, stored);
    }

    [TestMethod]
    [DataRow("'500.0'")]
    [DataRow("500")]
    [DataRow("2.5")]
    public void Apply_NoAffinity_LeavesTheValueAlone(string literal)
    {
        SqlValue value = StoredValues.Literal(literal);

        SqlValue applied = SqlAffinityConversion.Apply(value, SqlAffinity.None);

        Assert.AreSame(value, applied, "3.2: an expression with no affinity is not converted.");
    }

    [TestMethod]
    public void Apply_NullValue_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => SqlAffinityConversion.Apply(null!, SqlAffinity.Text));
    }
}
