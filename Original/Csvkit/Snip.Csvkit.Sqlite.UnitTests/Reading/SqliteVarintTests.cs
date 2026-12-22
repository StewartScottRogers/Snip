using Snip.Csvkit.Sql;
using Snip.Csvkit.Sqlite.Reading;

namespace Snip.Csvkit.Sqlite.UnitTests.Reading;

/// <summary>Varints (fileformat2.html 1.6).</summary>
[TestClass]
public sealed class SqliteVarintTests
{
    [TestMethod]
    [DataRow("00", 0L)]
    [DataRow("7F", 127L)]
    [DataRow("8100", 128L)]
    [DataRow("8000", 0L, DisplayName = "Not the shortest form")]
    [DataRow("FFFFFFFFFFFFFF7F", 72057594037927935L, DisplayName = "Eight bytes: 2^56-1")]
    [DataRow("808080808080808001", 1L, DisplayName = "The ninth byte gives eight bits")]
    [DataRow("80808080808080807F", 127L)]
    [DataRow("FFFFFFFFFFFFFFFFFF", -1L)]
    [DataRow("C08080808080808000", long.MinValue)]
    public void Read_EachLength_ReadsTheValueAndMovesPastIt(string hexadecimal, long expected)
    {
        byte[] bytes = Convert.FromHexString("AA" + hexadecimal + "BB");
        int offset = 1;

        long value = SqliteVarint.Read(bytes, ref offset);

        Assert.AreEqual(expected, value);
        Assert.AreEqual(bytes.Length - 1, offset);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("80")]
    [DataRow("8080808080808080", DisplayName = "Without the ninth byte")]
    public void Read_BytesEndingFirst_IsMalformed(string hexadecimal)
    {
        byte[] bytes = Convert.FromHexString(hexadecimal);

        SqlException error = Assert.ThrowsExactly<SqlException>(() =>
        {
            int offset = 0;
            SqliteVarint.Read(bytes, ref offset);
        });

        Assert.AreEqual("database disk image is malformed", error.Message);
    }
}
