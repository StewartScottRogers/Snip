using System.Text;
using static Snip.Csvkit.In2csv.UnitTests.Xls.XlsFixture;

namespace Snip.Csvkit.In2csv.UnitTests.Xls;

/// <summary><see cref="In2csv.Xls.XlsSharedStrings"/>: xlrd 2.0.2's <c>unpack_SST_table</c>.</summary>
[TestClass]
public sealed class XlsSharedStringsTests
{
    [TestMethod]
    public void Read_AStringSplitOverRecords_ChangesItsEncodingWithTheRecord()
    {
        byte[] first = Table(2, U16(6), [0], "hea"u8.ToArray());
        byte[] second = Record(0x003C, [1], Encoding.Unicode.GetBytes("дер"), U16(2), [0x0C], U16(1), I32(3), "ab"u8.ToArray(), I32(0));

        XlsRun.Writes("heaдер\nab\nab\n", Book(first, second, Record(0x003C, [1, 2, 3]), 0, 1, -1));
    }

    [TestMethod]
    public void Read_FormattingRunsSplitOverRecords_AreSteppedOver()
    {
        byte[] first = Table(2, U16(1), [8], U16(2), "a"u8.ToArray(), I32(0));

        XlsRun.Writes("a\nb\n", Book(first, Record(0x003C, I32(0), Unicode("b")), [], 0, 1));
    }

    [TestMethod]
    [DataRow(1, DisplayName = "Past the end")]
    [DataRow(-2, DisplayName = "Before the start")]
    public void Read_AnIndexOutsideTheTable_RaisesIndexError(int index) =>
        XlsRun.Fails("IndexError: list index out of range", Book(SharedStrings("a"), [], [], index));

    [TestMethod]
    public void Read_ADamagedTable_RaisesWhatPythonDoes()
    {
        byte[] halfAString = Table(1, U16(9), [0], "ab"u8.ToArray());

        XlsRun.Fails("AssertionError: ", Book(Table(9, Unicode("a")), [], []));
        XlsRun.Fails("IndexError: list index out of range", Book(halfAString, [], []));
        XlsRun.Fails("IndexError: index out of range", Book(Table(1, U16(9)), [], []));
        XlsRun.Fails("IndexError: index out of range", Book(halfAString, Record(0x003C), []));
        XlsRun.Fails("error: unpack requires a buffer of 4 bytes", Book(Table(1, U16(1), [8], U16(2), "a"u8.ToArray(), I32(0), [0]), [], []));
    }

    [TestMethod]
    public void Read_ANegativePhoneticSize_IsRefusedWhereXlrdReadsTheStringAgainAndAgain() => XlsRun.Fails(
        "XLRDError: SST corruption: a string's phonetic size is negative",
        Book(Table(int.MaxValue, U16(1), [4], I32(-8), "a"u8.ToArray()), [], []));

    private static byte[] Table(int count, params byte[][] strings) => Record(0x00FC, [I32(count), I32(count), .. strings]);

    /// <summary>A workbook with these globals, whose first column holds the shared strings of these indexes.</summary>
    private static byte[] Book(byte[] table, byte[] next, byte[] last, params int[] indexes) =>
        OneSheetWithGlobals([CellFormat(0), table, next, last], [.. indexes.Select((index, row) => SharedLabel(row, 0, index))]);
}
