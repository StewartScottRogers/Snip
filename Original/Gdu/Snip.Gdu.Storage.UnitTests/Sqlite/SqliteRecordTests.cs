namespace Snip.Gdu.Storage.Sqlite;

[TestClass]
public sealed class SqliteRecordTests
{
    [TestMethod]
    [DataRow(0L, "0208")]
    [DataRow(1L, "0209")]
    [DataRow(2L, "020102")]
    [DataRow(-1L, "0201FF")]
    [DataRow(127L, "02017F")]
    [DataRow(128L, "02020080")]
    [DataRow(40000L, "0203009C40")]
    [DataRow(1797985687L, "02046B2B1597")]
    [DataRow(5000000000L, "020500012A05F200")]
    [DataRow(long.MinValue, "02068000000000000000")]
    public void Encode_Integer_TakesItsSmallestForm(long value, string expected)
    {
        byte[] record = SqliteRecord.Encode(value);

        Assert.AreEqual(expected, Convert.ToHexString(record));
        Assert.AreEqual(value, SqliteRecord.Decode(record)[0]);
    }

    [TestMethod]
    public void Encode_TextAndNull_ReadBack()
    {
        byte[] record = SqliteRecord.Encode(null, "é", "");

        Assert.AreEqual("0400110DC3A9", Convert.ToHexString(record));
        CollectionAssert.AreEqual(new object?[] { null, "é", "" }, SqliteRecord.Decode(record));
    }

    // gdu 6.0.0 stores the bytes of a name on Linux as they are.
    [TestMethod]
    public void Encode_NameThatIsNotUtf8_KeepsItsBytes()
    {
        byte[] record = SqliteRecord.Encode("x\uDCFF");

        Assert.AreEqual("021178FF", Convert.ToHexString(record));
        Assert.AreEqual("x\uDCFF", SqliteRecord.Decode(record)[0]);
    }

    [TestMethod]
    [DataRow("02073FF0000000000000", DisplayName = "a real number")]
    [DataRow("020EAA", DisplayName = "a blob")]
    public void Decode_ValueGduNeverStores_IsNull(string record) =>
        Assert.IsNull(SqliteRecord.Decode(Convert.FromHexString(record))[0]);

    [TestMethod]
    [DataRow("00", DisplayName = "a header shorter than its own length")]
    [DataRow("0501", DisplayName = "a header past the end")]
    [DataRow("0204FF", DisplayName = "a body past the end")]
    [DataRow("020A", DisplayName = "a reserved serial type")]
    [DataRow("020B", DisplayName = "the other reserved serial type")]
    [DataRow("0AFFFFFFFFFFFFFFFFFF", DisplayName = "a negative serial type")]
    public void Decode_ContradictsItsHeader_IsMalformed(string record) =>
        Assert.ThrowsExactly<SqliteCorruptException>(() => SqliteRecord.Decode(Convert.FromHexString(record)));
}
