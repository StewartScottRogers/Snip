using static Snip.Csvkit.Sqlite.UnitTests.Reading.DatabaseFiles;
using static Snip.Csvkit.Sqlite.UnitTests.Reading.SqliteFileBuilder;

namespace Snip.Csvkit.Sqlite.UnitTests.Reading;

/// <summary>The record format (fileformat2.html 2.1), read through a one-row table with a column of no affinity.</summary>
[TestClass]
public sealed class SqliteRecordTests
{
    private const string Malformed = "database disk image is malformed";

    // The serial type table of 2.1.
    [TestMethod]
    [DataRow(0, "", "null")]
    [DataRow(1, "80", "integer:-128")]
    [DataRow(1, "7F", "integer:127")]
    [DataRow(2, "FF7F", "integer:-129")]
    [DataRow(3, "010000", "integer:65536")]
    [DataRow(3, "800000", "integer:-8388608")]
    [DataRow(4, "7FFFFFFF", "integer:2147483647")]
    [DataRow(5, "800000000000", "integer:-140737488355328")]
    [DataRow(6, "8000000000000000", "integer:-9223372036854775808")]
    [DataRow(6, "7FFFFFFFFFFFFFFF", "integer:9223372036854775807")]
    [DataRow(7, "3FF8000000000000", "real:1.5")]
    [DataRow(7, "FFF0000000000000", "real:-Infinity")]
    [DataRow(7, "7FF8000000000000", "null", DisplayName = "A NaN is NULL")]
    [DataRow(8, "", "integer:0")]
    [DataRow(9, "", "integer:1")]
    [DataRow(12, "", "blob:")]
    [DataRow(16, "00FF", "blob:00FF")]
    [DataRow(13, "", "text:")]
    [DataRow(19, "616263", "text:abc")]
    public void Read_EachSerialType_ReadsItsValue(int serialType, string content, string expected)
    {
        CollectionAssert.AreEqual(new[] { expected }, Query(Read(OneRecord(RawRecord((serialType, Convert.FromHexString(content))))), "SELECT a FROM t"));
    }

    [TestMethod]
    [DataRow("", DisplayName = "No header")]
    [DataRow("00", DisplayName = "Header length 0")]
    [DataRow("03 00", DisplayName = "Header longer than the record")]
    [DataRow("FFFFFFFFFFFFFFFFFF", DisplayName = "Negative header length")]
    [DataRow("02 0A", DisplayName = "Reserved serial type 10")]
    [DataRow("02 0B", DisplayName = "Reserved serial type 11")]
    [DataRow("0A FFFFFFFFFFFFFFFFFF", DisplayName = "Negative serial type")]
    [DataRow("0A BFFFFFFFFFFFFFFFFF", DisplayName = "Text of 2^62 bytes")]
    [DataRow("02 80", DisplayName = "Serial type running past the header")]
    [DataRow("02 06 00", DisplayName = "Value past the record's end")]
    public void Read_RecordContradictingItself_IsMalformed(string record)
    {
        Assert.AreEqual(Malformed, ErrorOf(OneRecord(Convert.FromHexString(record.Replace(" ", string.Empty, StringComparison.Ordinal)))));
    }

    [TestMethod]
    public void Read_TextNotInTheEncoding_IsRefused()
    {
        Assert.AreEqual("could not decode text as utf-8", ErrorOf(OneRecord(RawRecord((17, [0x41, 0xFF])))));
    }

    private static byte[] OneRecord(byte[] record)
    {
        SqliteFileBuilder builder = new();
        return builder.Schema("table", "t", "t", (long)builder.AddLeaf((1, record)), "CREATE TABLE t(a)").Build();
    }
}
