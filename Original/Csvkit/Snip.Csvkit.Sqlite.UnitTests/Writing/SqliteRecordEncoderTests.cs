using System.Text;
using Snip.Csvkit.Sql;
using Snip.Csvkit.Sql.Storage;
using Snip.Csvkit.Sqlite.Writing;

namespace Snip.Csvkit.Sqlite.UnitTests.Writing;

/// <summary>The record format (fileformat2.html 2.1).</summary>
[TestClass]
public sealed class SqliteRecordEncoderTests
{
    private static readonly Encoding StrictUtf8 = new UTF8Encoding(false, true);

    /// <summary>The serial type table of 2.1: the fewest bytes that hold the integer, and none for 0 and 1.</summary>
    [TestMethod]
    [DataRow(0L, "0208")]
    [DataRow(1L, "0209")]
    [DataRow(2L, "020102")]
    [DataRow(-1L, "0201FF")]
    [DataRow(127L, "02017F")]
    [DataRow(128L, "02020080")]
    [DataRow(-128L, "020180")]
    [DataRow(-129L, "0202FF7F")]
    [DataRow(32767L, "02027FFF")]
    [DataRow(32768L, "0203008000")]
    [DataRow(-32769L, "0203FF7FFF")]
    [DataRow(8388607L, "02037FFFFF")]
    [DataRow(8388608L, "020400800000")]
    [DataRow(2147483647L, "02047FFFFFFF")]
    [DataRow(2147483648L, "0205000080000000")]
    [DataRow(140737488355327L, "02057FFFFFFFFFFF")]
    [DataRow(140737488355328L, "02060000800000000000")]
    [DataRow(-140737488355329L, "0206FFFF7FFFFFFFFFFF")]
    [DataRow(long.MinValue, "02068000000000000000")]
    public void Encode_Integer_TakesTheSmallestSerialType(long value, string expected)
    {
        Assert.AreEqual(expected, Encoded(SqlValue.FromInteger(value)));
    }

    [TestMethod]
    public void Encode_OtherStorageClasses_TakeTheirSerialTypes()
    {
        string record = Encoded(SqlValue.Null, SqlValue.FromReal(1.5), SqlValue.FromText("é"), SqlValue.FromBlob([1, 2, 3]), SqlValue.FromText(string.Empty), SqlValue.FromBlob([]));

        // Types: NULL 0, REAL 7, TEXT 2N+13, BLOB 2N+12.
        Assert.AreEqual("07" + "00" + "07" + "11" + "12" + "0D" + "0C" + "3FF8000000000000" + "C3A9" + "010203", record);
    }

    /// <summary>The header's length counts itself: 127 bytes need one byte, 128 would, but then take two and are 129.</summary>
    [TestMethod]
    [DataRow(126, "7F")]
    [DataRow(127, "8101")]
    [DataRow(128, "8102")]
    [DataRow(16381, "FF7F")]
    [DataRow(16382, "818001", DisplayName = "16384 bytes take a third byte, and are then 16385")]
    public void Encode_HeaderLength_CountsItsOwnBytes(int nulls, string expected)
    {
        string record = Encoded([.. Enumerable.Repeat(SqlValue.Null, nulls)]);

        Assert.AreEqual(expected + string.Concat(Enumerable.Repeat("00", nulls)), record);
    }

    [TestMethod]
    public void Encode_HalfASurrogatePair_IsRefused()
    {
        SqlException error = Assert.ThrowsExactly<SqlException>(() => Encoded(SqlValue.FromText("a\uD83D")));

        Assert.AreEqual("could not encode text as utf-8", error.Message);
    }

    /// <summary>limits.html 1: SQLITE_MAX_LENGTH, 1,000,000,000 by default. The text is SQLite's.</summary>
    [TestMethod]
    public void RequireReadableLength_PastSqlitesLimit_IsRefused()
    {
        SqliteRecordEncoder.RequireReadableLength(1_000_000_000);

        SqlException error = Assert.ThrowsExactly<SqlException>(() => SqliteRecordEncoder.RequireReadableLength(1_000_000_001));

        Assert.AreEqual("string or blob too big", error.Message);
    }

    private static string Encoded(params SqlValue[] values) => Convert.ToHexString(SqliteRecordEncoder.Encode(values, StrictUtf8));
}
