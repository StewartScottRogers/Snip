using Snip.Csvkit.Sqlite.UnitTests.Reading;
using Snip.Csvkit.Sqlite.Writing;

namespace Snip.Csvkit.Sqlite.UnitTests.Writing;

/// <summary>Varints (fileformat2.html 1.6).</summary>
[TestClass]
public sealed class SqliteVarintEncoderTests
{
    [TestMethod]
    [DataRow(0L, "00")]
    [DataRow(127L, "7F")]
    [DataRow(128L, "8100")]
    [DataRow(16383L, "FF7F")]
    [DataRow(16384L, "818000")]
    [DataRow(0x00FFFFFFFFFFFFFFL, "FFFFFFFFFFFFFF7F")]
    [DataRow(0x0100000000000000L, "80C080808080808000", DisplayName = "57 bits take the ninth byte")]
    [DataRow(long.MaxValue, "BFFFFFFFFFFFFFFFFF")]
    [DataRow(-1L, "FFFFFFFFFFFFFFFFFF")]
    [DataRow(long.MinValue, "C08080808080808000")]
    public void Encode_Value_IsTheShortestVarint(long value, string expected)
    {
        byte[] varint = SqliteVarintEncoder.Encode(value);

        Assert.AreEqual(expected, Convert.ToHexString(varint));
        Assert.AreEqual(expected, Convert.ToHexString(SqliteFileBuilder.Varint(value)));
    }
}
