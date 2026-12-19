using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Storage;
using static Snip.Csvkit.Sql.UnitTests.Evaluation.EvaluatedExpressions;

namespace Snip.Csvkit.Sql.UnitTests.Evaluation;

/// <summary>
/// CAST to each affinity: sqlite.org <c>lang_expr.html</c> section 13 ("CAST expressions"), SQLite 3.50.4
/// documentation. Rows marked observed come from the sqlite3 3.50.4 shell.
/// </summary>
[TestClass]
public sealed class SqlCastTests
{
    [TestMethod]
    [DataRow("CAST('12abc' AS INTEGER)", "integer:12", DisplayName = "13: the longest integer prefix")]
    [DataRow("CAST('123e+5' AS INTEGER)", "integer:123", DisplayName = "13: an exponent is no part of the integer prefix")]
    [DataRow("CAST('  -12.9' AS INTEGER)", "integer:-12", DisplayName = "13: leading spaces are ignored")]
    [DataRow("CAST('+5' AS INTEGER)", "integer:5")]
    [DataRow("CAST(' - 5' AS INTEGER)", "integer:0", DisplayName = "Observed: a sign must touch its digits")]
    [DataRow("CAST('abc' AS INTEGER)", "integer:0", DisplayName = "13: no integer prefix gives 0")]
    [DataRow("CAST('.5' AS INTEGER)", "integer:0")]
    [DataRow("CAST('0x10' AS INTEGER)", "integer:0", DisplayName = "13: hexadecimal stops at the x")]
    [DataRow("CAST('99999999999999999999' AS INTEGER)", "integer:9223372036854775807", DisplayName = "13: clamped to the greatest integer")]
    [DataRow("CAST('-99999999999999999999' AS INTEGER)", "integer:-9223372036854775808", DisplayName = "13: clamped to the least integer")]
    [DataRow("CAST(-1.9 AS INTEGER)", "integer:-1", DisplayName = "13: a REAL truncates toward zero")]
    [DataRow("CAST(1e300 AS INTEGER)", "integer:9223372036854775807", DisplayName = "13: a REAL beyond 64 bits is clamped")]
    [DataRow("CAST(-1e300 AS INTEGER)", "integer:-9223372036854775808")]
    [DataRow("CAST(x'3132' AS INTEGER)", "integer:12", DisplayName = "13: a BLOB is first converted to TEXT")]
    [DataRow("CAST(7 AS INT)", "integer:7")]
    [DataRow("CAST(NULL AS INTEGER)", "null", DisplayName = "13: NULL stays NULL")]
    public void Apply_Integer_ReadsTheIntegerPrefix(string sql, string expected)
    {
        string value = Describe(sql);

        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    [DataRow("CAST('12.5e1x' AS REAL)", "real:125.0", DisplayName = "13: the longest real prefix")]
    [DataRow("CAST('abc' AS REAL)", "real:0.0", DisplayName = "13: no prefix gives 0.0")]
    [DataRow("CAST('  .5' AS REAL)", "real:0.5")]
    [DataRow("CAST('1e400' AS REAL)", "real:Inf")]
    [DataRow("CAST(x'312e35' AS REAL)", "real:1.5")]
    [DataRow("CAST('-' AS REAL)", "real:0.0")]
    [DataRow("CAST('1.' AS REAL)", "real:1.0")]
    [DataRow("CAST(5 AS REAL)", "real:5.0")]
    [DataRow("CAST(2.5 AS DOUBLE)", "real:2.5")]
    [DataRow("CAST(NULL AS REAL)", "null")]
    public void Apply_Real_ReadsTheRealPrefix(string sql, string expected)
    {
        string value = Describe(sql);

        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    [DataRow("CAST(1.5 AS TEXT)", "text:1.5")]
    [DataRow("CAST(1e20 AS TEXT)", "text:1.0e+20")]
    [DataRow("CAST(12 AS VARCHAR(3))", "text:12", DisplayName = "13: VARCHAR has TEXT affinity")]
    [DataRow("CAST(x'4142' AS TEXT)", "text:AB", DisplayName = "13: a BLOB's bytes read as text")]
    [DataRow("CAST('a' AS TEXT)", "text:a")]
    [DataRow("CAST(NULL AS TEXT)", "null")]
    public void Apply_Text_RendersTheValue(string sql, string expected)
    {
        string value = Describe(sql);

        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    [DataRow("CAST(1 AS BLOB)", "blob:X'31'", DisplayName = "13: no affinity converts to a BLOB through TEXT")]
    [DataRow("CAST(1.5 AS BLOB)", "blob:X'312E35'")]
    [DataRow("CAST('ab' AS BLOB)", "blob:X'6162'")]
    [DataRow("CAST(x'41' AS BLOB)", "blob:X'41'")]
    [DataRow("CAST(NULL AS BLOB)", "null")]
    public void Apply_Blob_ConvertsThroughText(string sql, string expected)
    {
        string value = Describe(sql);

        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    [DataRow("CAST('12' AS NUMERIC)", "integer:12", DisplayName = "13: integer text gives an INTEGER")]
    [DataRow("CAST('12.0' AS NUMERIC)", "integer:12", DisplayName = "13: a whole real below 2^51 gives an INTEGER")]
    [DataRow("CAST('12.5' AS NUMERIC)", "real:12.5")]
    [DataRow("CAST('1e3' AS NUMERIC)", "integer:1000")]
    [DataRow("CAST('2251799813685247.0' AS NUMERIC)", "integer:2251799813685247", DisplayName = "13: 2^51 - 1 is lossless")]
    [DataRow("CAST('2251799813685248.0' AS NUMERIC)", "real:2.25179981368525e+15", DisplayName = "Observed: 2^51 itself stays REAL")]
    [DataRow("CAST('-2251799813685248.0' AS NUMERIC)", "integer:-2251799813685248", DisplayName = "Observed: -2^51 becomes an INTEGER")]
    [DataRow("CAST('1e16' AS NUMERIC)", "real:1.0e+16")]
    [DataRow("CAST('9223372036854775808' AS NUMERIC)", "real:9.22337203685478e+18", DisplayName = "13: beyond 64 bits gives a REAL")]
    [DataRow("CAST('12abc' AS NUMERIC)", "integer:12", DisplayName = "Observed: the numeric prefix")]
    [DataRow("CAST('12.5abc' AS NUMERIC)", "real:12.5")]
    [DataRow("CAST('abc' AS NUMERIC)", "integer:0")]
    [DataRow("CAST('-0.0' AS NUMERIC)", "integer:0")]
    [DataRow("CAST('1.5e400' AS NUMERIC)", "real:Inf")]
    [DataRow("CAST(x'3132' AS NUMERIC)", "integer:12")]
    [DataRow("CAST(12.0 AS NUMERIC)", "real:12.0", DisplayName = "13: a REAL is unchanged")]
    [DataRow("CAST(12 AS NUMERIC)", "integer:12")]
    [DataRow("CAST('1.5' AS foo)", "real:1.5", DisplayName = "datatype3 3.1: an unknown type name has NUMERIC affinity")]
    [DataRow("CAST('1' AS)", "integer:1", DisplayName = "Observed: no type name casts as NUMERIC")]
    [DataRow("CAST('a' AS)", "integer:0")]
    [DataRow("CAST(NULL AS NUMERIC)", "null")]
    public void Apply_Numeric_GivesIntegerOrReal(string sql, string expected)
    {
        string value = Describe(sql);

        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    [DataRow("", SqlAffinity.Numeric)]
    [DataRow("BLOB", SqlAffinity.Blob)]
    [DataRow("varchar(10)", SqlAffinity.Text)]
    public void AffinityOfTypeName_TypeName_IsTheCastsAffinity(string typeName, SqlAffinity expected)
    {
        SqlAffinity affinity = SqlCast.AffinityOfTypeName(typeName);

        Assert.AreEqual(expected, affinity);
    }

    [TestMethod]
    public void Apply_NoAffinity_IsABlob()
    {
        SqlValue value = SqlCast.Apply(SqlValue.FromInteger(1), SqlAffinity.None);

        Assert.AreEqual(SqlStorageClass.Blob, value.StorageClass);
    }

    [TestMethod]
    public void PublicConversions_NullArgument_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => SqlCast.AffinityOfTypeName(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => SqlCast.Apply(null!, SqlAffinity.Text));
        Assert.ThrowsExactly<ArgumentNullException>(() => SqlCast.ToText(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => SqlCast.ToBlob(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => SqlCast.ToInteger(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => SqlCast.ToReal(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => SqlCast.ToNumeric(null!));
    }
}
