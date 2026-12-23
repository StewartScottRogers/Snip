namespace Snip.Gdu.Storage.Sqlite;

[TestClass]
public sealed class SqliteVarintTests
{
    [TestMethod]
    [DataRow(0L, "00")]
    [DataRow(127L, "7F")]
    [DataRow(128L, "8100")]
    [DataRow(16384L, "818000")]
    [DataRow(0x00FFFFFFFFFFFFFF, "FFFFFFFFFFFFFF7F")]
    [DataRow(0x0100000000000000, "80C080808080808000")]
    [DataRow(-1L, "FFFFFFFFFFFFFFFFFF")]
    [DataRow(long.MinValue, "C08080808080808000")]
    public void Encode_Value_ReadsBack(long value, string expected)
    {
        byte[] encoded = SqliteVarint.Encode(value);
        int offset = 0;

        Assert.AreEqual(expected, Convert.ToHexString(encoded));
        Assert.AreEqual(value, SqliteVarint.Read(encoded, ref offset));
        Assert.AreEqual(encoded.Length, offset);
    }

    [TestMethod]
    public void Read_CutShort_IsMalformed()
    {
        int offset = 0;

        Assert.ThrowsExactly<SqliteCorruptException>(() => SqliteVarint.Read([0x81], ref offset));
    }
}
