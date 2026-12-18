using System.Numerics;
using System.Text;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.In2csv.Dbf;
using Snip.Csvkit.In2csv.Table;

namespace Snip.Csvkit.In2csv.UnitTests.Dbf;

/// <summary>dbfread 2.0.7's <c>FieldParser</c> (<c>dbfread/field_parser.py</c>).</summary>
[TestClass]
public sealed class DbfFieldParserTests
{
    private static readonly DbfFieldParser Parser = new("cp1252", 0x03, null);

    private static object? Parse(char type, string data, DbfFieldParser? parser = null) =>
        (parser ?? Parser).Parse(new DbfField("F", type, data.Length), Encoding.Latin1.GetBytes(data));

    private static object? Parse(char type, byte[] data, DbfFieldParser? parser = null) =>
        (parser ?? Parser).Parse(new DbfField("F", type, data.Length), data);

    private static byte[] Little(long value, int size) => BitConverter.GetBytes(value)[..size];

    private static PythonException Fails(char type, string data) => Assert.ThrowsExactly<PythonException>(() => Parse(type, data));

    [TestMethod]
    public void Parse_Text_IsDecodedAndTrimmedAtTheEnd()
    {
        Assert.AreEqual(" Zo\u00e9", Parse('C', " Zo\u00e9 \0 "));
        Assert.AreEqual("v", Parse('V', "v  "));
    }

    [TestMethod]
    [DataRow("20230115", "2023-01-15", DisplayName = "A date")]
    [DataRow("        ", null, DisplayName = "Blank")]
    [DataRow("00000000", null, DisplayName = "Zeroes")]
    public void Parse_Date_IsADateOrNone(string data, string? expected)
    {

        Assert.AreEqual(expected, Parse('D', data) is { } date ? AgateValueCast.Str(date) : null);
    }

    [TestMethod]
    [DataRow("20230230", DisplayName = "February 30")]
    [DataRow("2023ab01", DisplayName = "Not digits")]
    [DataRow("2023", DisplayName = "Too short: int(b'') fails")]
    public void Parse_InvalidDate_RaisesValueError(string data)
    {
        PythonException error = Fails('D', data);

        Assert.AreEqual(("ValueError", $"invalid date b'{data}'"), (error.TypeName, error.Message));
    }

    [TestMethod]
    public void Parse_Numbers_AreIntsFloatsOrNone()
    {
        Assert.AreEqual(2.5, Parse('F', " **2.5 "));
        Assert.IsNull(Parse('F', "  ** "));
        Assert.AreEqual(new BigInteger(-12), Parse('N', " -12"));
        Assert.AreEqual(1.5, Parse('N', " 1,5"));
        Assert.IsNull(Parse('N', "* *"));
        Assert.AreEqual("could not convert string to float: b'abc'", Fails('N', " abc").Message);
        Assert.AreEqual(new BigInteger(-2), Parse('I', Little(-2, 4)));
        Assert.AreEqual(new BigInteger(7), Parse('+', Little(7, 4)));
        Assert.AreEqual(1.25, Parse('O', BitConverter.GetBytes(1.25)));
        Assert.AreEqual("unpack requires a buffer of 4 bytes", Fails('I', "abc").Message);
    }

    [TestMethod]
    [DataRow("T", true)]
    [DataRow("y", true)]
    [DataRow("", true, DisplayName = "Empty: b'' in b'TtYy' is True")]
    [DataRow("N", false)]
    [DataRow("f", false)]
    [DataRow("?", null)]
    [DataRow(" ", null)]
    public void Parse_Logical_IsTheSubstringTest(string data, bool? expected)
    {
        Assert.AreEqual(expected, Parse('L', data));
    }

    [TestMethod]
    public void Parse_IllegalLogical_RaisesValueError()
    {
        Assert.AreEqual("Illegal value for logical field: b'X'", Fails('L', "X").Message);
    }

    [TestMethod]
    public void Parse_Timestamp_IsAJulianDayAndMilliseconds()
    {
        byte[] data = [.. Little(2451545, 4), .. Little(3600500, 4)];

        Assert.AreEqual("2000-01-01 01:00:00.500000", AgateValueCast.Str(Parse('T', data)));
        Assert.IsNull(Parse('@', "        "));
        Assert.IsNull(Parse('T', new byte[8]));
    }

    [TestMethod]
    [DataRow(1, 0, "ValueError", "ordinal must be >= 1", DisplayName = "Before year 1")]
    [DataRow(1721425 + 3652060, 0, "ValueError", "year 10000 is out of range", DisplayName = "Past year 9999")]
    [DataRow(5373850, 0, "ValueError", "year 10000 is out of range", DisplayName = "The last day of a 400-year cycle")]
    [DataRow(5375311, 0, "ValueError", "year 10004 is out of range", DisplayName = "The last day of a 4-year cycle")]
    [DataRow(1721425 + 3652059, 86400000, "OverflowError", "date value out of range", DisplayName = "Midnight after 9999-12-31")]
    public void Parse_TimestampOutOfRange_Raises(long day, long milliseconds, string type, string message)
    {
        byte[] data = [.. Little(day, 4), .. Little(milliseconds, 4)];

        PythonException error = Assert.ThrowsExactly<PythonException>(() => Parse('T', data));

        Assert.AreEqual((type, message), (error.TypeName, error.Message));
    }

    [TestMethod]
    [DataRow(12345L, "1.2345")]
    [DataRow(10000L, "1")]
    [DataRow(-5000L, "-0.5")]
    public void Parse_Currency_IsTenThousandths(long value, string expected)
    {
        Assert.AreEqual(expected, Parse('Y', Little(value, 8))!.ToString());
    }

    [TestMethod]
    public void Parse_OtherTypes_AreRawOrMemos()
    {
        Assert.AreEqual(3.5, Parse('B', BitConverter.GetBytes(3.5), new DbfFieldParser("ascii", 0x30, null)));
        Assert.IsNull(Parse('B', "         1"));
        Assert.IsNull(Parse('G', "          "));
        Assert.IsNull(Parse('P', new byte[4]));
        Assert.IsNull(Parse('M', "1234567890"));
        CollectionAssert.AreEqual(new byte[] { 1, 2 }, (byte[])Parse('0', new byte[] { 1, 2 })!);
    }

    [TestMethod]
    public void Parse_Memo_ReadsTheMemoFile()
    {
        DbfMemoFile memos = DbfMemoFile.Open("t.dbt", [.. new byte[512], .. "memo\u001a"u8], 0x83);
        DbfFieldParser parser = new("ascii", 0x83, memos);

        Assert.AreEqual("memo", Parse('M', "         1", parser));
        Assert.AreEqual("memo", Parse('M', Little(1, 4), parser));
        Assert.IsNull(Parse('M', "  \0       ", parser));
        CollectionAssert.AreEqual("memo"u8.ToArray(), (byte[])Parse('G', "1", parser)!);
        Assert.IsNull(Parse('P', "0", parser));
        Assert.AreEqual("Memo index is not an integer: b'x'", Assert.ThrowsExactly<PythonException>(() => Parse('M', "x", parser)).Message);
    }

    [TestMethod]
    public void Parse_BinaryFoxProMemo_IsBytes()
    {
        byte[] header = new byte[512];
        header[7] = 16;
        byte[] memo = [0, 0, 0, 0, 0, 0, 0, 2, 0xAA, 0xBB];
        DbfFieldParser parser = new("ascii", 0x30, DbfMemoFile.Open("t.FPT", [.. header, .. new byte[16], .. memo], 0x30));

        CollectionAssert.AreEqual(new byte[] { 0xAA, 0xBB }, (byte[])Parse('M', Little(33, 4), parser)!);
    }
}
