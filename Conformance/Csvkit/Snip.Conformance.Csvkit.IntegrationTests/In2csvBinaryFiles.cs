using System.Globalization;
using Snip.Csvkit.In2csv.UnitTests.Dbf;
using Snip.Csvkit.In2csv.UnitTests.Excel;
using Snip.Csvkit.In2csv.UnitTests.Xls;

namespace Snip.Conformance.Csvkit;

/// <summary>
/// The xls, xlsx and dbf files in2csv's cases convert, beyond the plain ones of <see cref="XlsFixture" />,
/// <see cref="XlsxFixture" /> and <see cref="DbfFixture" />, whose builders they use. Every column has a name, because
/// csvkit's warning about one without prints the path agate is installed at.
/// </summary>
internal static class In2csvBinaryFiles
{
    /// <summary>The name of the second sheet of <see cref="CellsXls" /> and <see cref="CellsXlsx" />, which is not ASCII.</summary>
    public const string SecondSheetName = "Größe 日本";

    private static readonly string[] Texts = ["Zoë, \"q\"", "日本語", "😀 e\u0301", " 007 "];

    /// <summary>Gets doubles whose shortest text needs 16 or 17 digits, or that are past the last exact integer.</summary>
    private static readonly string[] Precise = ["0.30000000000000004", "9007199254740993", "123456789012345680", "1.0000000000000002"];

    /// <summary>Gets the smallest and largest doubles, and the smallest that is not subnormal.</summary>
    private static readonly string[] Extremes = ["4.9406564584124654E-324", "1.7976931348623157E+308", "-1.7976931348623157E+308", "2.2250738585072014E-308"];

    /// <summary>Gets serial dates: the first day, both sides of the 29 February 1900 Excel invented, and a recent day.</summary>
    private static readonly string[] Days = ["1", "59", "61", "45350"];

    /// <summary>Gets serial dates with a time, down to the second and to a fraction of one.</summary>
    private static readonly string[] Moments = ["45350.999988425923", "45350.5", "45350.123456789", "2.25"];

    private static readonly string[] Times = ["0", "0.5", "0.999988425923", "0.041666666666666664"];

    /// <summary>Gets durations in days: under one, over one, and over a month with a fraction of a second.</summary>
    private static readonly string[] Spans = ["0.5", "1.25", "31.000011574", "0"];

    /// <summary>Gets a workbook of text, numbers, dates, times, booleans and empty cells, and a second sheet named <see cref="SecondSheetName" />.</summary>
    public static byte[] CellsXls { get; } = XlsFixture.CompoundFile(XlsFixture.Stream(Globals(), ("Cells", XlsCells()), (SecondSheetName, XlsSecond())));

    /// <summary>Gets the cells of <see cref="CellsXls" /> in a workbook whose dates count from 1904.</summary>
    public static byte[] Cells1904Xls { get; } = XlsFixture.CompoundFile(XlsFixture.Stream(
        [XlsFixture.Record(0x0022, XlsFixture.U16(1)), .. Globals()], ("Cells", XlsCells())));

    /// <summary>Gets the cells of <see cref="CellsXls" /> as an xlsx workbook.</summary>
    public static byte[] CellsXlsx { get; } = XlsxOf(string.Empty, ("Cells", XlsxCells()), (SecondSheetName, XlsxSecond()));

    /// <summary>Gets the cells of <see cref="CellsXlsx" /> in a workbook whose dates count from 1904.</summary>
    public static byte[] Cells1904Xlsx { get; } = XlsxOf("<workbookPr date1904=\"1\"/>", ("Cells", XlsxCells()));

    /// <summary>Gets a Visual FoxPro table (cp1252) of the types that hold binary numbers: integer, double, currency and date with time.</summary>
    public static byte[] BinaryNumbersDbf { get; } = DbfFixture.Table(
        0x30,
        0x03,
        [("COUNT", 'I', 4, 0), ("RATIO", 'O', 8, 0), ("PRICE", 'Y', 8, 4), ("STAMP", 'T', 8, 0)],
        [
            BinaryNumbersRecord(int.MaxValue, 0.30000000000000004, 12345678, 2460311, 45296000),
            BinaryNumbersRecord(int.MinValue, double.MaxValue, long.MaxValue, 0, 0),
            BinaryNumbersRecord(0, 5E-324, -1, 2415021, 86399999),
        ]);

    /// <summary>Gets a table of numbers written as text: at the edge of a float's precision, with a comma, starred out and blank, and blank dates and logicals.</summary>
    public static byte[] TextNumbersDbf { get; } = DbfFixture.Table(
        0x03,
        0x00,
        [("NUM", 'N', 20, 5), ("FLT", 'F', 20, 5), ("DAY", 'D', 8, 0), ("OK", 'L', 1, 0)],
        [
            " " + "0.30000000000000004".PadLeft(20) + "9007199254740993".PadLeft(20) + "19000101" + "Y",
            " " + "12345678901234567890" + "1.0000000000000002".PadLeft(20) + "99991231" + "n",
            " " + "1,5".PadLeft(20) + new string('*', 20) + "        " + "?",
            " " + new string(' ', 20) + "-1e300".PadLeft(20) + "00000000" + " ",
        ]);

    /// <summary>Gets a dBASE III table (cp1252) whose NOTE field points at the memos of <see cref="NotesDbt" />: the first, the second, and none.</summary>
    public static byte[] NotesDbf { get; } = DbfFixture.Table(
        0x83, 0x03, [("ID", 'N', 2, 0), ("NOTE", 'M', 10, 0)], ["  1         1", "  2         2", "  3          "]);

    /// <summary>Gets the memo file of <see cref="NotesDbf" />: a header block, a memo of two lines and one that is not ASCII, each in a block of 512 bytes.</summary>
    public static byte[] NotesDbt { get; } = [.. MemoBlock([3]), .. MemoBlock([.. "one\r\ntwo"u8, 0x1A, 0x1A]), .. MemoBlock([0x5A, 0x6F, 0xEB, 0x1A, 0x1A])];

    /// <summary>A table of one text field whose bytes are given, under a language driver byte.</summary>
    /// <param name="languageDriver">The header's code page mark.</param>
    /// <param name="text">The field's bytes.</param>
    /// <returns>The file.</returns>
    public static byte[] TextDbf(byte languageDriver, params byte[] text) =>
        DbfFixture.Table(0x03, languageDriver, [("WORD", 'C', 12, 0)], [[(byte)' ', .. text, .. Enumerable.Repeat((byte)' ', 12 - text.Length)]]);

    /// <summary>An xls workbook of three one-column sheets, the second with the name given.</summary>
    /// <param name="secondSheetName">The name, which Excel need not allow.</param>
    /// <returns>The file.</returns>
    public static byte[] ThreeSheetXls(string secondSheetName)
    {
        byte[][] records = [XlsFixture.Label(0, 0, "k"), XlsFixture.Label(1, 0, "v")];
        return XlsFixture.CompoundFile(XlsFixture.Stream([XlsFixture.CellFormat(0)], ("First", records), (secondSheetName, records), ("Last", records)));
    }

    /// <summary>An xlsx workbook of three one-column sheets, the second with the name given.</summary>
    /// <param name="secondSheetName">The name, which Excel need not allow; no character of it may need escaping in XML.</param>
    /// <returns>The file.</returns>
    public static byte[] ThreeSheetXlsx(string secondSheetName)
    {
        string sheet = XlsxFixture.Sheet("A1:A2", Row(1, Text("k")) + Row(2, Text("v")));
        return XlsxOf(string.Empty, ("First", sheet), (secondSheetName, sheet), ("Last", sheet));
    }

    private static byte[][] Globals() =>
        [XlsFixture.Record(0x0042, XlsFixture.U16(1200)), XlsFixture.CellFormat(0), XlsFixture.CellFormat(14), XlsFixture.CellFormat(22), XlsFixture.CellFormat(21), XlsFixture.CellFormat(46)];

    /// <summary>The columns text, precise, extreme, day, moment, time, ok, span, mixed (a text, a number, a date and a boolean) and gaps; the last row holds only a text.</summary>
    private static byte[][] XlsCells()
    {
        List<byte[]> records = [XlsFixture.Dimensions(6, 10)];
        records.AddRange(Headings.Select((heading, column) => XlsFixture.Label(0, column, heading)));
        for (int index = 0; index < Texts.Length; index++)
        {
            int row = index + 1;
            records.AddRange(
            [
                XlsFixture.Label(row, 0, Texts[index]),
                XlsFixture.Number(row, 1, Double(Precise[index])),
                XlsFixture.Number(row, 2, Double(Extremes[index])),
                XlsFixture.Number(row, 3, Double(Days[index]), 1),
                XlsFixture.Number(row, 4, Double(Moments[index]), 2),
                XlsFixture.Number(row, 5, Double(Times[index]), 3),
                XlsFixture.BooleanOrError(row, 6, (byte)(index % 2), 0),
                XlsFixture.Number(row, 7, Double(Spans[index]), 4),
                XlsMixed(row, index),
            ]);
            if (index % 2 == 1)
            {
                records.Add(XlsFixture.Number(row, 9, index));
            }
        }

        records.Add(XlsFixture.Label(5, 0, "end"));
        return [.. records];
    }

    private static byte[] XlsMixed(int row, int index) => index switch
    {
        0 => XlsFixture.Label(row, 8, "x"),
        1 => XlsFixture.Number(row, 8, 7),
        2 => XlsFixture.Number(row, 8, 45350, 1),
        _ => XlsFixture.BooleanOrError(row, 8, 1, 0),
    };

    private static string XlsxMixed(int index) => index switch
    {
        0 => Text("x"),
        1 => Number("7"),
        2 => Number("45350", 1),
        _ => "<c r=\"{0}\" t=\"b\"><v>1</v></c>",
    };

    private static byte[][] XlsSecond() => [XlsFixture.Label(0, 0, "größe"), XlsFixture.Label(0, 1, "n"), XlsFixture.Label(1, 0, "日"), XlsFixture.Number(1, 1, 2)];

    private static string[] Headings => ["text", "precise", "extreme", "day", "moment", "time", "ok", "span", "mixed", "gaps"];

    private static string XlsxCells()
    {
        string rows = Row(1, [.. Headings.Select(Text)]);
        for (int index = 0; index < Texts.Length; index++)
        {
            rows += Row(
                index + 2,
                Text(Texts[index]),
                Number(Precise[index]),
                Number(Extremes[index]),
                Number(Days[index], 1),
                Number(Moments[index], 2),
                Number(Times[index], 3),
                $"<c r=\"{{0}}\" t=\"b\"><v>{index % 2}</v></c>",
                Number(Spans[index], 4),
                XlsxMixed(index),
                index % 2 == 1 ? Number(index.ToString(CultureInfo.InvariantCulture)) : string.Empty);
        }

        return XlsxFixture.Sheet("A1:J6", rows + Row(6, Text("end")));
    }

    private static string XlsxSecond() => XlsxFixture.Sheet("A1:B2", Row(1, Text("größe"), Text("n")) + Row(2, Text("日"), Number("2")));

    /// <summary>A row of cells from column A on; each cell's text holds <c>{0}</c> where its reference goes, and an empty one is left out.</summary>
    private static string Row(int number, params string[] cells) =>
        $"<row r=\"{number}\">" + string.Concat(cells.Select((cell, column) => cell.Replace("{0}", $"{(char)('A' + column)}{number}", StringComparison.Ordinal))) + "</row>";

    private static string Text(string text) => $"<c r=\"{{0}}\" t=\"inlineStr\"><is><t xml:space=\"preserve\">{text}</t></is></c>";

    private static string Number(string value, int style = 0) => $"<c r=\"{{0}}\" s=\"{style}\"><v>{value}</v></c>";

    private static byte[] XlsxOf(string workbookHead, params (string Name, string Xml)[] sheets) => XlsxFixture.Zip(XlsxFixture.Package(
        string.Concat(sheets.Select((sheet, index) => $"<sheet name=\"{sheet.Name}\" sheetId=\"{index + 1}\" r:id=\"rId{index + 1}\"/>")),
        workbookHead + "<bookViews><workbookView activeTab=\"0\"/></bookViews>",
        [.. sheets.Select((sheet, index) => ($"rId{index + 1}", $"worksheets/sheet{index + 1}.xml", sheet.Xml))]));

    private static byte[] MemoBlock(byte[] content) => [.. content, .. new byte[512 - content.Length]];

    private static double Double(string text) => double.Parse(text, CultureInfo.InvariantCulture);

    /// <summary>A record: the integer, the double, the currency in ten-thousandths, and the Julian day with its milliseconds.</summary>
    private static byte[] BinaryNumbersRecord(int count, double ratio, long price, int day, int milliseconds) =>
        [(byte)' ', .. XlsFixture.I32(count), .. XlsFixture.F64(ratio), .. BitConverter.GetBytes(price), .. XlsFixture.I32(day), .. XlsFixture.I32(milliseconds)];
}
