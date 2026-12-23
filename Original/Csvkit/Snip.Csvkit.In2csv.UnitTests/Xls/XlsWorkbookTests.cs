using System.IO.Compression;
using System.Text;
using static Snip.Csvkit.In2csv.UnitTests.Xls.XlsFixture;

namespace Snip.Csvkit.In2csv.UnitTests.Xls;

/// <summary><see cref="In2csv.Xls.XlsWorkbook"/> and <see cref="In2csv.Xls.XlsEncoding"/>: xlrd 2.0.2's <c>open_workbook</c>, <c>parse_globals</c> and <c>derive_encoding</c>.</summary>
[TestClass]
public sealed class XlsWorkbookTests
{
    private const string NoCodePage = "*** No CODEPAGE record, no encoding_override: will use 'iso-8859-1'\n";

    [TestMethod]
    public void Open_NoBytes_RaisesTypeErrorForThePathItWasNotGiven() =>
        XlsRun.Fails("TypeError: expected str, bytes or os.PathLike object, not NoneType", []);

    [TestMethod]
    [DataRow("xl\\Workbook.xml", "Excel xlsx file")]
    [DataRow("xl/workbook.bin", "Excel 2007 xlsb file")]
    [DataRow("content.xml", "Openoffice.org ODS file")]
    [DataRow("other.txt", "Unknown ZIP file")]
    public void Open_AZipPackage_IsRefusedByWhatItHolds(string part, string kind) => XlsRun.Fails($"XLRDError: {kind}; not supported", Zip(part));

    [TestMethod]
    public void Open_AZipSignatureAlone_RaisesBadZipFile() => XlsRun.Fails("BadZipFile: File is not a zip file", Encoding.Latin1.GetBytes("PK\u0003\u0004zzzz"));

    [TestMethod]
    [DataRow(new string[0], "word\nПривет\n", DisplayName = "The CODEPAGE record's cp1251")]
    [DataRow(new[] { "-n" }, "Лист\n", DisplayName = "The sheet's name")]
    [DataRow(new[] { "--encoding-xls", "cp1252" }, "word\nÏðèâåò\n", DisplayName = "--encoding-xls is encoding_override, and wins")]
    [DataRow(new[] { "--encoding-xls", "mac_cyrillic" }, "word\nѕривет\n", DisplayName = "--encoding-xls with a Macintosh codec")]
    public void Open_ABiff5Workbook_DecodesItsByteStrings(string[] options, string expected) => XlsRun.Writes(expected, CyrillicBook, options);

    [TestMethod]
    public void Open_ANameReadWithoutTheOverride_IsNotFoundWithIt() =>
        XlsRun.Fails("XLRDError: No sheet named <'Лист'>", CyrillicBook, "word\nÏðèâåò\n", "--write-sheets", "-", "--encoding-xls", "cp1252");

    [TestMethod]
    public void Open_ABiff5WorkbookWithoutACodePage_WarnsAndTakesLatin1()
    {
        byte[] file = Biff5("Sheet", 0);

        XlsRun.Writes(NoCodePage + "word\nÏðèâåò\n", file);
        XlsRun.Writes("word\nПривет\n", file, "--encoding-xls", "cp1251");
        XlsRun.Writes(NoCodePage + "Sheet\n", file, "-n");
    }

    [TestMethod]
    [DataRow(10007, "ѕривет", DisplayName = "A Macintosh code page")]
    [DataRow(32769, "Ïðèâåò", DisplayName = "Excel's own number for cp1252")]
    public void Open_ACodePageXlrdNames_IsDecodedByItsCodec(int codePage, string expected) => XlsRun.Writes($"word\n{expected}\n", Biff5("Sheet", codePage));

    [TestMethod]
    [DataRow(5, DisplayName = "Under 300")]
    [DataRow(2000, DisplayName = "Over 1999")]
    public void Open_AnUnknownCodePage_ReportsItAndRaisesLookupError(int codePage) => XlsRun.Fails(
        $"LookupError: unknown encoding: unknown_codepage_{codePage}",
        Biff5("Sheet", codePage),
        $"ERROR *** codepage {codePage} -> encoding 'unknown_codepage_{codePage}' -> LookupError: unknown encoding: unknown_codepage_{codePage}\n");

    [TestMethod]
    public void Open_ACodecThatCannotDecodeAscii_ReportsIt()
    {
        byte[] file = Biff5("Sheet", 0);

        (int exitCode, string output, string error) = In2csvRunner.Run(["--encoding-xls", "utf-16-le", "x.xls"], TextReader.Null, new Dictionary<string, byte[]> { ["x.xls"] = file }, out _);

        Assert.StartsWith("ERROR *** codepage None -> encoding 'utf-16-le' -> UnicodeDecodeError: ", output);
        Assert.StartsWith("Your file is not \"utf-8-sig\" encoded.", error);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    [DataRow(9, DisplayName = "A code page BIFF8 does not know is UTF-16")]
    [DataRow(1252, DisplayName = "One it knows does not matter")]
    public void Open_ABiff8WorkbookWithAnotherCodePage_ReadsItsOwnStrings(int codePage) =>
        XlsRun.Writes("д\n", OneSheetWithGlobals([Record(0x0042, U16(codePage))], Label(0, 0, "д")));

    [TestMethod]
    public void Open_AnEncryptedWorkbook_RaisesXlrdError() => XlsRun.Fails("XLRDError: Workbook is encrypted", OneSheetWithGlobals([Record(0x002F, new byte[6])]));

    [TestMethod]
    public void Open_DatesFrom1904_AreCountedFromThere() => XlsRun.Writes(
        "d\n1904-01-01T06:00:00\n1904-04-10T00:00:00\n",
        OneSheetWithGlobals([CellFormat(14), Record(0x0022, U16(1))], Label(0, 0, "d"), Number(1, 0, 0.25), Number(2, 0, 100)));

    [TestMethod]
    public void Open_AnotherDateMode_FailsAnAssertion() => XlsRun.Fails("AssertionError: ", OneSheetWithGlobals([Record(0x0022, U16(2))]));

    [TestMethod]
    public void SetCountry_ASheetsRecordMustAgree()
    {
        byte[][] globals = [Record(0x008C, U16(1), U16(1))];

        XlsRun.Writes("a\n", OneSheetWithGlobals(globals, Record(0x008C, U16(1), U16(1)), Label(0, 0, "a")));
        XlsRun.Fails("AssertionError: ", OneSheetWithGlobals(globals, Record(0x008C, U16(1), U16(2))));
        XlsRun.Fails("AssertionError: ", OneSheetWithGlobals([Record(0x008C, U16(0), U16(1))], Record(0x008C, U16(1), U16(1))));
    }

    [TestMethod]
    public void Open_ExternalSheets_RunOverContinueRecords()
    {
        byte[] references = Record(0x0017, U16(2), new byte[6]);

        XlsRun.Writes("a\n", OneSheetWithGlobals([references, Record(0x003C, new byte[6]), Record(0x0018, new byte[20])], Label(0, 0, "a")));
        XlsRun.Fails("XLRDError: Missing CONTINUE after EXTERNSHEET record", OneSheetWithGlobals([references, Eof()]));
    }

    [TestMethod]
    public void Open_ExternalSheetsAndNamesWithoutACodePage_WarnForEachRecord()
    {
        byte[][] globals = [Record(0x0017, [1, 2]), Record(0x0018, new byte[20])];

        XlsRun.Writes(
            NoCodePage + NoCodePage + NoCodePage + "a\n",
            Stream(Bof(5, 0x0500), Bof(0x10, 0x0500), _ => [1, (byte)'S'], globals, ("S", [Record(0x0204, At(0, 0), U16(1), "a"u8.ToArray())])));
    }

    [TestMethod]
    public void NumberType_AFormatTheWorkbookLacks_RaisesKeyError() => XlsRun.Fails("KeyError: 9", OneSheet(Label(0, 0, "a"), Number(1, 0, 1, 9)));

    [TestMethod]
    public void NumberType_NoFormatsOrAnUndefinedOne_IsANumber()
    {
        XlsRun.Writes("a\n45000.0\n", OneSheetWithGlobals([], Label(0, 0, "a"), Number(1, 0, 45000)));
        XlsRun.Writes("a\n45000.0\n", OneSheetWithGlobals([CellFormat(500), Format(500, "yyyy")], Label(0, 0, "a"), Number(1, 0, 45000)));
    }

    [TestMethod]
    public void NumberType_AFormatRecordOverAStandardCode_Wins() => XlsRun.Writes(
        "a\n45000.0\n2023-03-15\n2023-03-16\n",
        OneSheetWithGlobals(
            [Format(1, "d"), Format(14, "0.00"), CellFormat(14), CellFormat(1), CellFormat(15)],
            Label(0, 0, "a"), Number(1, 0, 45000), Number(2, 0, 45000, 1), Number(3, 0, 45001, 2)),
        "-I");

    [TestMethod]
    public void NumberType_ABiff5Format_IsReadByItsByteString()
    {
        byte[][] globals = [Record(0x0042, U16(1252)), Record(0x041E, U16(170), [1], "d"u8.ToArray()), Record(0x00E0, U16(0), U16(170), new byte[12])];

        XlsRun.Writes("a\n1900-01-05\n", Stream(Bof(5, 0x0500), Bof(0x10, 0x0500), _ => [1, (byte)'S'], globals, ("S", [Record(0x0204, At(0, 0), U16(0)), Number(0, 0, 5)])), "-H");
    }

    [TestMethod]
    public void ReadSheetNames_AChart_IsLeftOut()
    {
        byte[] file = CompoundFile([.. Bof(5), .. Record(0x0085, I32(100000), [0, 2], Unicode("S", 1)), .. Eof()]);

        XlsRun.Writes(string.Empty, file, "-n");
        XlsRun.Fails("IndexError: list index out of range", file);
    }

    private static byte[] Zip(string part)
    {
        using MemoryStream buffer = new();
        using (ZipArchive zip = new(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            zip.CreateEntry(part);
        }

        return buffer.ToArray();
    }
}
