using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.In2csv.Excel;
using Snip.Csvkit.In2csv.Table;

namespace Snip.Csvkit.In2csv.UnitTests.Excel;

/// <summary>openpyxl 3.1.5's <c>load_workbook(read_only=True, data_only=True)</c> (<c>openpyxl/reader/excel.py</c>, <c>reader/workbook.py</c>).</summary>
[TestClass]
public sealed class XlsxWorkbookTests
{
    private const string ChartsheetType = "http://schemas.openxmlformats.org/officeDocument/2006/relationships/chartsheet";
    private const string TwoSheets = "<sheet name=\"Data\" sheetId=\"1\" r:id=\"rId1\"/><sheet name=\"Second\" sheetId=\"2\" r:id=\"rId2\"/>";

    private static Dictionary<string, string> Parts(string sheets = TwoSheets, string head = "") =>
        XlsxFixture.Package(sheets, head, ("rId1", "worksheets/sheet1.xml", XlsxFixture.DataSheet), ("rId2", "worksheets/sheet2.xml", XlsxFixture.SecondSheet));

    private static (XlsxWorkbook Book, string Warnings) Load(byte[] bytes)
    {
        using StringWriter error = new();
        XlsxWorkbook book = XlsxWorkbook.Load(bytes, new AgateWarnings(error, false));
        return (book, error.ToString());
    }

    private static PythonException LoadFails(byte[] bytes) => Assert.ThrowsExactly<PythonException>(() => Load(bytes));

    [TestMethod]
    public void Load_Book_ListsTheSheetsAndTheActiveOne()
    {
        (XlsxWorkbook book, string warnings) = Load(XlsxFixture.Book);

        CollectionAssert.AreEqual(new[] { "Data", "Second" }, book.SheetNames.ToArray());
        Assert.AreEqual("Data", book.Active!.Title);
        Assert.AreEqual("Second", book.ByName("Second").Title);
        Assert.AreEqual("Second", book.ByIndex(1).Title);
        Assert.AreEqual(string.Empty, warnings);
    }

    [TestMethod]
    public void Load_NoContentTypes_RaisesKeyError()
    {
        PythonException error = LoadFails(XlsxFixture.Zip(new Dictionary<string, string> { ["a.xml"] = "<a/>" }));

        Assert.AreEqual("\"There is no item named '[Content_Types].xml' in the archive\"", error.Message);
    }

    [TestMethod]
    public void Load_NoWorkbookPart_RaisesOSError()
    {
        PythonException error = LoadFails(XlsxFixture.With(Parts(), "[Content_Types].xml", "<Types><Default Extension=\"xml\" ContentType=\"application/xml\"/></Types>"));

        Assert.AreEqual(("OSError", "File contains no valid workbook part"), (error.TypeName, error.Message));
    }

    [TestMethod]
    public void Load_DefaultWorkbookTypeWithoutStringsOrStyles_ReadsXlWorkbook()
    {
        Dictionary<string, string> parts = Parts();
        parts["[Content_Types].xml"] = $"<Types><Default Extension=\"xml\" ContentType=\"{XlsxFixture.WorkbookContentType}\"/></Types>";
        parts.Remove("xl/styles.xml");

        (XlsxWorkbook book, _) = Load(XlsxFixture.Zip(parts));

        CollectionAssert.AreEqual(new[] { "Data", "Second" }, book.SheetNames.ToArray());
        Assert.AreEqual("General", book.Active!.Worksheet!.Styles.NumberFormat(0));
    }

    [TestMethod]
    public void Load_Date1904_UsesTheMacEpoch()
    {
        (XlsxWorkbook book, _) = Load(XlsxFixture.Zip(Parts(head: "<workbookPr date1904=\"true\"/>")));

        XlsxCell date = book.Active!.Worksheet!.IterRows(2, 2).Single()[2]!;

        Assert.AreEqual("2027-01-02 00:00:00", In2csvValueStr.Str(date.Value));
    }

    [TestMethod]
    [DataRow("<workbookPr date1904=\"0\"/>", "Data", DisplayName = "date1904 false; no views: the first sheet is active")]
    [DataRow("<bookViews><workbookView/></bookViews>", "Data", DisplayName = "A view without activeTab")]
    [DataRow("<bookViews><workbookView activeTab=\"1\"/><workbookView activeTab=\"0\"/></bookViews>", "Second", DisplayName = "The first view's activeTab")]
    public void Load_BookViews_ChooseTheActiveSheet(string head, string expected)
    {
        (XlsxWorkbook book, _) = Load(XlsxFixture.Zip(Parts(head: head)));

        Assert.AreEqual(expected, book.Active!.Title);
    }

    [TestMethod]
    public void Load_ActiveTabPastTheSheets_HasNoActiveSheet()
    {
        (XlsxWorkbook book, _) = Load(XlsxFixture.Zip(Parts(head: "<bookViews><workbookView activeTab=\"7\"/></bookViews>")));

        Assert.IsNull(book.Active);
        Assert.AreEqual(("IndexError", "list index out of range"), (Assert.ThrowsExactly<PythonException>(() => book.ByIndex(2)).TypeName, "list index out of range"));
        Assert.AreEqual("'Worksheet Nope does not exist.'", Assert.ThrowsExactly<PythonException>(() => book.ByName("Nope")).Message);
    }

    [TestMethod]
    public void Load_SheetWithoutId_WarnsAndLeavesItOut()
    {
        (XlsxWorkbook book, string warnings) = Load(XlsxFixture.Zip(Parts("<sheet name=\"Bad\" sheetId=\"9\"/>" + TwoSheets)));

        CollectionAssert.AreEqual(new[] { "Data", "Second" }, book.SheetNames.ToArray());
        Assert.AreEqual("openpyxl/reader/workbook.py:84: UserWarning: File contains an invalid specification for 0. This will be removed\n  warn(msg)\n", warnings);
    }

    [TestMethod]
    public void Load_SheetWithUnknownId_RaisesKeyError()
    {
        PythonException error = LoadFails(XlsxFixture.Zip(Parts("<sheet name=\"Bad\" sheetId=\"9\" r:id=\"rId9\"/>")));

        Assert.AreEqual(("KeyError", "'rId9'"), (error.TypeName, error.Message));
    }

    [TestMethod]
    public void Load_SheetWhosePartIsMissing_IsLeftOut()
    {
        (XlsxWorkbook book, _) = Load(XlsxFixture.With(Parts(), "xl/worksheets/sheet1.xml", null));

        CollectionAssert.AreEqual(new[] { "Second" }, book.SheetNames.ToArray());
    }

    [TestMethod]
    public void Load_Chartsheet_IsListedWithoutCells()
    {
        Dictionary<string, string> parts = ChartsheetParts();
        parts["xl/chartsheets/_rels/chart1.xml.rels"] = "<Relationships/>";

        (XlsxWorkbook book, _) = Load(XlsxFixture.Zip(parts));

        CollectionAssert.AreEqual(new[] { "Chart", "Data" }, book.SheetNames.ToArray());
        Assert.IsNull(book.Active!.Worksheet);
        Assert.AreEqual("Data", book.ByIndex(0).Title);
    }

    [TestMethod]
    public void Load_ChartsheetWithoutRelationships_RaisesAttributeError()
    {
        PythonException error = LoadFails(XlsxFixture.Zip(ChartsheetParts()));

        Assert.AreEqual(("AttributeError", "'list' object has no attribute 'find'"), (error.TypeName, error.Message));
    }

    [TestMethod]
    public void Load_OverrideWithoutPartName_ReadsTheRoot()
    {
        Dictionary<string, string> parts = Parts();
        parts["[Content_Types].xml"] = parts["[Content_Types].xml"].Replace("PartName=\"/xl/sharedStrings.xml\" ", string.Empty, StringComparison.Ordinal);

        PythonException error = LoadFails(XlsxFixture.Zip(parts));

        Assert.AreEqual("\"There is no item named '' in the archive\"", error.Message);
    }
    [TestMethod]
    public void Load_SheetWithoutName_IsTitledEmpty()
    {
        (XlsxWorkbook book, _) = Load(XlsxFixture.Zip(Parts("<sheet sheetId=\"1\" r:id=\"rId1\"/>")));

        CollectionAssert.AreEqual(new[] { string.Empty }, book.SheetNames.ToArray());
    }
    private static Dictionary<string, string> ChartsheetParts()
    {
        Dictionary<string, string> parts = Parts("<sheet name=\"Chart\" sheetId=\"3\" r:id=\"rId3\"/><sheet name=\"Data\" sheetId=\"1\" r:id=\"rId1\"/>");
        parts["xl/_rels/workbook.xml.rels"] = parts["xl/_rels/workbook.xml.rels"].Replace("</Relationships>", $"<Relationship Id=\"rId3\" Type=\"{ChartsheetType}\" Target=\"chartsheets/chart1.xml\"/></Relationships>", StringComparison.Ordinal);
        parts["xl/chartsheets/chart1.xml"] = "<chartsheet/>";
        return parts;
    }
}
