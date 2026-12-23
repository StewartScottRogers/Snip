using System.Text;
using Snip.Csvkit.In2csv.Xls;
using static Snip.Csvkit.In2csv.UnitTests.Xls.XlsFixture;

namespace Snip.Csvkit.In2csv.UnitTests.Xls;

/// <summary><see cref="XlsSheetReader"/>, <see cref="XlsSheet"/> and <see cref="XlsText"/>: xlrd 2.0.2's <c>Sheet.read</c>.</summary>
[TestClass]
public sealed class XlsSheetReaderTests
{
    private const string Warnings =
        "*** ERROR *** STANDARDWIDTH 3 b'\\x01\\x00A'\n"
        + "*** WARNING: DEFAULTROWHEIGHT record len is 2, should be 4; assuming BIFF2 format\n"
        + "*** WARNING: DEFAULTROWHEIGHT record len is 6, should be 4; ignoring this record\n"
        + "WARNING *** SCL rcd sheet 0: should have 0.1 <= num/den <= 4; got 1/0\n"
        + "WARNING *** SCL rcd sheet 0: should have 0.1 <= num/den <= 4; got 9/1\n"
        + "*** Unexpected embedded BOF (0x0809) at offset 178: version=0x0600 type=0x0010\n";

    [TestMethod]
    public void Read_PackedNumbers_AreIntegersOrDoublesPerhapsInHundredths() => XlsRun.Writes(
        "a\n1.0\n1.0\n-5.0\n-0.05\n1.0\n",
        OneSheet(Label(0, 0, "a"), Rk(1, 0, 0x3FF00000), Rk(2, 0, 0x40590001), Rk(3, 0, (-4 * 5) + 2), Rk(4, 0, (-4 * 5) + 3), Record(0x00BD, U16(5), U16(0), U16(0), I32(6), U16(0))));

    [TestMethod]
    public void Read_ARunOfPackedNumbers_FillsTheRow() =>
        XlsRun.Writes("a,b\n1.0,2023-03-15\n", OneSheet(Record(0x00BD, U16(0), U16(0), U16(0), I32(6), U16(1), I32((45000 << 2) | 2), U16(1))), "-H", "-I");

    [TestMethod]
    public void Read_FormulaResults_AreNumbersTextBooleansOrErrors() => XlsRun.Writes(
        "f\n2.5\nstr\n1\n15\n\"\"\nsh\nabжё\n9.0\n8.0\n",
        OneSheet(
            Label(0, 0, "f"),
            Formula(1, 0, F64(2.5)),
            Formula(2, 0, Special(0)), Record(0x0207, Unicode("str")),
            Formula(3, 0, Special(1, 1)),
            Formula(4, 0, Special(2, 15)),
            Formula(5, 0, Special(3)),
            Formula(6, 0, Special(0)), Record(0x04BC, new byte[10]), Record(0x0207, Unicode("sh")),
            Formula(7, 0, Special(0)), Record(0x0221, new byte[14]), Record(0x0207, U16(4), [0], "ab"u8.ToArray()), Record(0x003C, [1], Encoding.Unicode.GetBytes("жё")),
            Formula(8, 0, F64(9), 0x0206),
            Formula(9, 0, F64(8), 0x0406)));

    [TestMethod]
    public void Read_AFormulaStringInABiff2Record_IsRead() =>
        XlsRun.Writes("h\nab\n", OneSheet(Label(0, 0, "h"), Formula(1, 0, Special(0)), Record(0x0007, U16(2), [0], "ab"u8.ToArray())));

    [TestMethod]
    public void Read_ADamagedFormula_RaisesWhatXlrdDoes()
    {
        byte[] text = Record(0x0207, U16(3), [0], "ab"u8.ToArray());

        XlsRun.Fails("XLRDError: unexpected special case (0x04) in FORMULA", OneSheet(Formula(1, 0, Special(4))));
        XlsRun.Fails("XLRDError: Expected SHRFMLA, ARRAY, TABLEOP* or STRING record; found 0x0204", OneSheet(Formula(1, 0, Special(0)), Label(0, 0, "x")));
        XlsRun.Fails("XLRDError: Expected STRING record; found 0x0204", OneSheet(Formula(1, 0, Special(0)), Record(0x0036), Label(0, 0, "x")));
        XlsRun.Fails("XLRDError: STRING/CONTINUE: expected 1 chars, found 2", OneSheet(Formula(1, 0, Special(0)), Record(0x0207, U16(1), [0], "ab"u8.ToArray())));
        XlsRun.Fails("XLRDError: Expected CONTINUE record; found record-type 0x000A", OneSheet(Formula(1, 0, Special(0)), text));
        XlsRun.Fails("error: unpack requires a buffer of 10 bytes", OneSheet(Formula(1, 0, Special(0)), Record(0x04BC)));
        XlsRun.Fails("IndexError: index out of range", OneSheet(Formula(1, 0, Special(0)), text, Record(0x003C)));
    }

    [TestMethod]
    public void Read_AFormulaStringPastTheBasicPlane_IsCountedInCodePoints() => XlsRun.Fails(
        "XLRDError: Expected CONTINUE record; found record-type 0x000A",
        OneSheet(Formula(1, 0, Special(0)), Record(0x0207, U16(2), [1], Encoding.Unicode.GetBytes("\U0001F600"))));

    [TestMethod]
    public void Read_Biff5Strings_AreInTheWorkbooksCodePage() => XlsRun.Writes(
        "word,d\nПривет,ab\n,xyz\n",
        Biff5(
            "Sheet", 1251,
            Record(0x0204, At(0, 1), U16(1), "d"u8.ToArray()),
            Record(0x00D6, At(1, 1), U16(2), "ab"u8.ToArray(), [1], [0, 0]),
            Formula(2, 1, Special(0)), Record(0x0207, U16(3), "xy"u8.ToArray()), Record(0x003C, "z"u8.ToArray())));

    [TestMethod]
    public void Read_LabelsWithRunsAndPhoneticSizes_KeepTheirText() => XlsRun.Writes(
        "a\nab\n\"\"\nrich\nq\n",
        OneSheet(
            Label(0, 0, "a"),
            Record(0x0204, At(1, 0), U16(2), [0x0C], U16(0), I32(0), "ab"u8.ToArray()),
            Record(0x0204, At(2, 0), U16(0)),
            Record(0x00D6, At(3, 0), Unicode("rich"), U16(1), I32(0)),
            Record(0x00D6, At(4, 0), U16(1), [0x0C], U16(1), I32(2), "q"u8.ToArray(), new byte[6], U16(0))));

    [TestMethod]
    public void Read_ADamagedRichString_RaisesWhatPythonDoes()
    {
        XlsRun.Fails("AssertionError: ", OneSheet(Record(0x00D6, At(1, 0), Unicode("rich"), U16(1), I32(0), [0])));
        XlsRun.Fails("error: unpack requires a buffer of 4 bytes", OneSheet(Record(0x00D6, At(1, 0), Unicode("rich"), U16(2), I32(0))));
        XlsRun.Fails("error: unpack requires a buffer of 2 bytes", OneSheet(Record(0x00D6, At(1, 0), U16(0))));
        XlsRun.Fails("error: unpack requires a buffer of 2 bytes", OneSheet(Record(0x00D6, At(1, 0), U16(0), [4], I32(int.MinValue))));
        XlsRun.Fails("error: unpack requires a buffer of 2 bytes", Biff5("Sheet", 1251, Record(0x00D6, At(1, 1), U16(2), "ab"u8.ToArray(), [2], [0, 0])));
    }

    [TestMethod]
    [DataRow(0x0204, 6, "IndexError: index out of range", DisplayName = "LABEL without its options byte")]
    [DataRow(0x0204, 1, "error: unpack requires a buffer of 6 bytes", DisplayName = "LABEL without its cell")]
    [DataRow(0x027E, 6, "IndexError: index out of range", DisplayName = "RK without its number")]
    [DataRow(0x027E, 7, "error: unpack requires a buffer of 8 bytes", DisplayName = "RK with part of its double")]
    [DataRow(0x00BD, 4, "error: unpack requires a buffer of 4 bytes", DisplayName = "MULRK's integer taken from its last column")]
    [DataRow(0x00FD, 11, "error: unpack requires a buffer of 10 bytes", DisplayName = "LABELSST of another size")]
    [DataRow(0x0200, 4, "error: unpack requires a buffer of 8 bytes", DisplayName = "DIMENSIONS cut short")]
    [DataRow(0x00A0, 2, "error: unpack requires a buffer of 4 bytes", DisplayName = "SCL cut short")]
    public void Read_ARecordOfAnotherSize_RaisesWhatPythonDoes(int code, int size, string error)
    {
        byte[] data = new byte[size];
        if (code == 0x0204 && size == 6)
        {
            data = [.. data, 2, 0];
        }
        else if (code == 0x00BD)
        {
            data = [.. data, 0, 0, 2, 0];
        }

        XlsRun.Fails(error, OneSheet(Record(code, data)));
    }

    [TestMethod]
    public void Read_ABooleanOrErrorOfAThirdKind_RaisesIndexError() => XlsRun.Fails("IndexError: tuple index out of range", OneSheet(BooleanOrError(0, 0, 1, 2)));

    [TestMethod]
    public void Read_AStandardWidthCutShort_IsReportedFirst() =>
        XlsRun.Fails("error: unpack requires a buffer of 2 bytes", OneSheet(Record(0x0099, [1])), "*** ERROR *** STANDARDWIDTH 1 b'\\x01'\n");

    [TestMethod]
    public void Read_RecordsXlrdWarnsOf_PrintBeforeTheCsv()
    {
        byte[] file = OneSheet(
            Label(0, 0, "a"),
            Record(0x0099, U16(1)), Record(0x0225, U16(0), U16(255)), Record(0x00A0, U16(3), U16(4)),
            Record(0x0099, [1, 0, 65]), Record(0x0225, U16(1)), Record(0x0225, new byte[6]), Record(0x00A0, U16(1), U16(0)), Record(0x00A0, U16(9), U16(1)),
            Bof(0x20), Label(9, 9, "in"), Eof(), Bof(0x10), Eof(),
            Label(1, 0, "b"));

        XlsRun.Writes(Warnings.Replace("178", "200", StringComparison.Ordinal) + "a\nb\n", file);
        XlsRun.Writes(Warnings.Replace("178", "200", StringComparison.Ordinal) + "Sheet1\n", file, "-n");
    }

    [TestMethod]
    [DataRow(0x0009, "0009")]
    [DataRow(0x0209, "0209")]
    [DataRow(0x0409, "0409")]
    public void Read_AnOldKindOfEmbeddedStream_IsSkippedToo(int code, string printed) => XlsRun.Writes(
        $"*** Unexpected embedded BOF (0x{printed}) at offset 108: version=0x0000 type=0x0010\na\nb\n",
        OneSheet(Label(0, 0, "a"), Record(code, U16(0), U16(0x10)), Label(0, 1, "in"), Eof(), Label(1, 0, "b")));

    [TestMethod]
    public void Read_Biff5Dimensions_AreShorter()
    {
        XlsRun.Writes("word\nПривет\n", Biff5("Sheet", 1251, Record(0x0200)));
        XlsRun.Fails("error: unpack requires a buffer of 6 bytes", Biff5("Sheet", 1251, Record(0x0200, new byte[7])));
    }

    /// <summary>Snip differs here: xlrd forgets the sheet's size but not its old cells, and writes a blank line for this file (ADR-0223).</summary>
    [TestMethod]
    public void Read_DimensionsAfterCells_StartTheSheetAgain() => XlsRun.Writes(
        "b\n",
        OneSheet(Label(5, 5, "gone"), Dimensions(1, 1), Record(0x0000), Label(0, 0, "b")));

    [TestMethod]
    public void Put_CellsOutOfOrder_WidenEveryRow() => XlsRun.Writes(
        "a,b,c,d,e,f\nh,,,,,\n,,,,,w\n,,,,,\n,,x,,,\n",
        OneSheet(Dimensions(1, 1), Label(3, 2, "x"), Label(0, 0, "h"), Label(1, 5, "w")),
        "-H");

    [TestMethod]
    public void Put_ACellOutsideTheSheet_FailsAnAssertion()
    {
        XlsRun.Fails("AssertionError: ", OneSheet(Number(0, 256, 1)));
        XlsRun.Fails("AssertionError: ", Biff5("Sheet", 1252, Number(16384, 0, 1)));
    }
}
