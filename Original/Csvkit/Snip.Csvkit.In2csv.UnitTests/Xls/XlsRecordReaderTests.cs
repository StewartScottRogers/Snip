using System.Text;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.In2csv.Xls;
using static Snip.Csvkit.In2csv.UnitTests.Xls.XlsFixture;

namespace Snip.Csvkit.In2csv.UnitTests.Xls;

/// <summary><see cref="XlsRecordReader"/>: xlrd 2.0.2's <c>getbof</c> and <c>get_record_parts</c>, through files that are bare records.</summary>
[TestClass]
public sealed class XlsRecordReaderTests
{
    private const string Corrupt = "XLRDError: Unsupported format, or corrupt file: ";

    [TestMethod]
    public void ReadGlobalsBof_ABareWorkbookStream_IsRead() =>
        XlsRun.Writes("a\nb\n", Stream([CellFormat(0)], ("S", [Label(0, 0, "a"), Label(1, 0, "b")])));

    [TestMethod]
    [DataRow("<html><body>", "Expected BOF record; found b'<html><b'", DisplayName = "A web page named .xls")]
    [DataRow("\t", "Expected BOF record; met end of file", DisplayName = "One byte")]
    [DataRow("\t\b\u0001", "Incomplete BOF record[1]; met end of file", DisplayName = "No length")]
    [DataRow("\t\b\u0001\0\0", "Invalid length (1) for BOF record type 0x0809", DisplayName = "A length under 4")]
    [DataRow("\t\b\u0015\0\0", "Invalid length (21) for BOF record type 0x0809", DisplayName = "A length over 20")]
    [DataRow("\t\b\u0010\0\0", "Incomplete BOF record[2]; met end of file", DisplayName = "Its data cut short")]
    public void ReadGlobalsBof_NoBofRecord_RaisesXlrdError(string content, string message) =>
        XlsRun.Fails(Corrupt + message, Encoding.Latin1.GetBytes(content));

    [TestMethod]
    public void ReadGlobalsBof_AStreamOfAnotherKind_RaisesXlrdError()
    {
        XlsRun.Fails(Corrupt + "Workspace file -- no spreadsheet data", Bof(0x0100));
        XlsRun.Fails(Corrupt + "BOF not workbook/worksheet: op=0x0809 vers=0x0600 strm=0x0010 build=3515 year=1996 -> BIFF80", Bof(0x0010));
        XlsRun.Fails(Corrupt + "BOF not workbook/worksheet: op=0x0409 vers=0x0000 strm=0x0020 build=0 year=0 -> BIFF40", Record(0x0409, U16(0), U16(0x20), U16(0)));
        XlsRun.Fails(Corrupt + "BOF not workbook/worksheet: op=0x0409 vers=0x0000 strm=0x0100 build=0 year=0 -> BIFF45", [.. Bof(0x0005), .. Record(0x0085, I32(29), [0, 0], Unicode("S", 1)), .. Eof(), .. Record(0x0409, U16(0), U16(0x100), U16(0))]);
        XlsRun.Fails("XLRDError: Can't determine file's BIFF version", Bof(0x0005, 0x1234));
    }

    [TestMethod]
    [DataRow(0x0009, 0x0010, 0, DisplayName = "BIFF2")]
    [DataRow(0x0209, 0x0010, 0, DisplayName = "BIFF3")]
    [DataRow(0x0409, 0x0010, 0, DisplayName = "BIFF4")]
    [DataRow(0x0409, 0x0100, 0, DisplayName = "BIFF4 workbook")]
    [DataRow(0x0809, 0x0010, 0x0300, DisplayName = "BIFF3 as another tool writes it")]
    public void ReadGlobalsBof_BeforeExcelFive_IsNotPortedYet(int code, int stream, int version) =>
        XlsRun.Fails("NotImplementedError: snip csv cannot read xls files from before Excel 5.0 yet", Record(code, U16(version), U16(stream), U16(0)));

    [TestMethod]
    [DataRow(2412, 1995, DisplayName = "A build of Excel 5")]
    [DataRow(1, 1993, DisplayName = "A year of Excel 5")]
    [DataRow(1, 1995, DisplayName = "Excel 95")]
    public void ReadGlobalsBof_ExcelFiveAndNinetyFive_ReadByteStrings(int build, int year)
    {
        byte[][] cells = [Record(0x0204, At(0, 0), U16(1), [0x80])];

        XlsRun.Writes("\u20AC\n", Stream(Bof(5, 0x0500, build, year), Bof(0x10, 0x0500), name => Unicode(name, 1)[..1], [Record(0x42, U16(1252))], (string.Empty, cells)));
    }

    [TestMethod]
    [DataRow(100000, DisplayName = "Past the end")]
    [DataRow(-5000, DisplayName = "Before the start")]
    public void ReadWorksheetBof_ASheetOutsideTheFile_RaisesXlrdError(int position) => XlsRun.Fails(
        Corrupt + "Expected BOF record; met end of file",
        CompoundFile([.. Bof(5), .. Record(0x0085, I32(position), [0, 0], Unicode("S", 1)), .. Eof()]));

    [TestMethod]
    public void Read_NoEofRecord_RaisesStructError() =>
        XlsRun.Fails("error: unpack requires a buffer of 4 bytes", Stream([CellFormat(0)], ("S", [Label(0, 0, "a")]))[..^4]);

    [TestMethod]
    public void Read_MoreThanTheLimitsAllow_RaisesMemoryError()
    {
        XlsRecordReader reader = new(Record(0x1234, new byte[6]), 0, new XlsLimits(1, 9, 0, 0));
        reader.Read();
        reader.Position = 0;

        PythonException error = Assert.ThrowsExactly<PythonException>(() => reader.Read());

        Assert.AreEqual("MemoryError", error.TypeName);
    }

    [TestMethod]
    [Timeout(60000, CooperativeCancellation = true)]
    public void Read_ManySheetsAtOneLargePosition_EndsInAnErrorSoon()
    {
        int position = 12 + (20000 * 13) + 4;
        byte[] body = [.. Bof(0x10), .. Enumerable.Repeat(Record(0x1234, new byte[8000]), 500).SelectMany(record => record), .. Eof()];
        byte[] atOnePosition = [.. Enumerable.Repeat(Record(0x0085, I32(position), [0, 0], Unicode("S", 1)), 20000).SelectMany(record => record)];

        XlsRun.Fails("MemoryError: the xls file's records are read more often than snip allows", [.. Bof(5), .. atOnePosition, .. Eof(), .. body], options: "-n");
    }
}
