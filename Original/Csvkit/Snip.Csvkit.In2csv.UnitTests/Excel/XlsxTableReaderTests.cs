using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.In2csv.Excel;
using Snip.Csvkit.In2csv.Table;

namespace Snip.Csvkit.In2csv.UnitTests.Excel;

/// <summary>agate-excel 0.4.3's <c>from_xlsx</c> (<c>agateexcel/table_xlsx.py</c>).</summary>
[TestClass]
public sealed class XlsxTableReaderTests
{
    private static XlsxReadOptions Options(bool header = true, bool reset = false) =>
        new(0, header, reset, CsvkitColumnTypes.Get(new CsvkitTypeArguments()).PossibleTypes, new AgateWarnings(TextWriter.Null, false));

    private static XlsxWorkbook Book(string sheetXml, string head = "")
    {
        byte[] bytes = XlsxFixture.Zip(XlsxFixture.Package("<sheet name=\"S\" sheetId=\"1\" r:id=\"rId1\"/>", head, ("rId1", "worksheets/sheet1.xml", sheetXml)));
        return XlsxWorkbook.Load(bytes, new AgateWarnings(TextWriter.Null, false));
    }

    private static string Csv(AgateTable table)
    {
        using StringWriter output = new();
        table.WriteCsv(output, lineNumbers: false);
        return output.ToString();
    }

    [TestMethod]
    public void Read_DatetimeOnTheMacEpochDay_IsATimeUnlessItsFormatHasADate_EvenAtMidnight()
    {
        XlsxWorkbook book = Book(XlsxFixture.Sheet(null, "<row><c t=\"d\"><v>1904-01-01T10:00:00</v></c><c t=\"d\" s=\"1\"><v>1904-01-01T10:00:00</v></c><c t=\"d\"><v>1904-01-01T00:00:00</v></c></row>"));

        string csv = Csv(XlsxTableReader.Read(book, null, Options(header: false)));

        Assert.AreEqual("a,b,c\n10:00:00,1904-01-01T10:00:00,00:00:00\n", csv);
    }

    [TestMethod]
    [DataRow(false, "'NoneType' object has no attribute 'max_column'", DisplayName = "No active sheet")]
    [DataRow(true, "'NoneType' object has no attribute 'reset_dimensions'", DisplayName = "No active sheet, --reset-dimensions")]
    public void Read_NoActiveSheet_RaisesAttributeError(bool reset, string expected)
    {
        XlsxWorkbook book = Book(XlsxFixture.Sheet(null, string.Empty), "<bookViews><workbookView activeTab=\"3\"/></bookViews>");

        Assert.AreEqual(expected, Assert.ThrowsExactly<PythonException>(() => XlsxTableReader.Read(book, null, Options(reset: reset))).Message);
    }

    [TestMethod]
    public void Read_Chartsheet_RaisesAttributeError()
    {
        Dictionary<string, string> parts = XlsxFixture.Package("<sheet name=\"C\" sheetId=\"1\" r:id=\"rId1\"/>", ("rId1", "chartsheets/c.xml", "<chartsheet/>"));
        parts["xl/_rels/workbook.xml.rels"] = parts["xl/_rels/workbook.xml.rels"].Replace("relationships/worksheet", "relationships/chartsheet", StringComparison.Ordinal);
        parts["xl/chartsheets/_rels/c.xml.rels"] = "<Relationships/>";
        XlsxWorkbook book = XlsxWorkbook.Load(XlsxFixture.Zip(parts), new AgateWarnings(TextWriter.Null, false));

        Assert.AreEqual("'Chartsheet' object has no attribute 'max_column'", Assert.ThrowsExactly<PythonException>(() => XlsxTableReader.Read(book, "C", Options())).Message);
    }

    [TestMethod]
    public void Read_HeaderWithAGap_NamesTheColumnByLetter()
    {
        using StringWriter error = new();
        XlsxReadOptions options = Options() with { Warnings = new AgateWarnings(error, false) };
        XlsxWorkbook book = Book(XlsxFixture.Sheet("A1:B3", "<row r=\"1\"><c r=\"B1\" t=\"str\"><v>x</v></c></row><row r=\"2\"><c><v>3</v></c><c><v>2</v></c></row><row r=\"3\"><c r=\"B3\"><v>5</v></c></row>"));

        string csv = Csv(XlsxTableReader.Read(book, 0, options));

        Assert.AreEqual("a,x\n3,2\n,5\n", csv);
        Assert.AreEqual("agate/utils.py:272: UnnamedColumnWarning: Column 0 has no name. Using \"a\".\n  warn_unnamed_column(i, new_value)\n", error.ToString());
    }
    [TestMethod]
    public void Read_EmptySheet_HasNoColumns()
    {
        XlsxWorkbook book = Book(XlsxFixture.Sheet("A1", string.Empty));

        Assert.AreEqual("\n", Csv(XlsxTableReader.Read(book, 0, Options())));
    }
}
