using System.Xml.Linq;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.In2csv.Excel;
using Snip.Csvkit.In2csv.Table;

namespace Snip.Csvkit.In2csv.UnitTests.Excel;

/// <summary>openpyxl 3.1.5's <c>ReadOnlyWorksheet</c>: <c>_get_size</c>, <c>_cells_by_row</c>, <c>_get_row</c> and <c>_calculate_dimension</c>.</summary>
[TestClass]
public sealed class XlsxWorksheetTests
{
    private static XlsxWorksheet Sheet(string? dimension, string rows)
    {
        AgateWarnings warnings = new(TextWriter.Null, false);
        return new XlsxWorksheet("S", XElement.Parse(XlsxFixture.Sheet(dimension, rows)), () => new XlsxCellReader([], XlsxStyles.Default, OpenpyxlDates.WindowsEpoch, warnings), XlsxStyles.Default);
    }

    private static string Render(IEnumerable<XlsxCell?[]> rows) =>
        string.Join("|", rows.Select(row => string.Join(",", row.Select(cell => cell is null ? "." : In2csvValueStr.Str(cell.Value)))));

    [TestMethod]
    [DataRow(null, null, null, DisplayName = "No dimension")]
    [DataRow("B2:D5", 4, 5, DisplayName = "A range")]
    public void Constructor_Dimension_GivesTheSize(string? dimension, int? maxColumn, int? maxRow)
    {
        XlsxWorksheet sheet = Sheet(dimension, string.Empty);

        Assert.AreEqual((maxColumn, maxRow), (sheet.MaxColumn, sheet.MaxRow));
    }

    [TestMethod]
    public void Constructor_DimensionAfterSheetData_IsNotRead()
    {
        XlsxWorksheet sheet = new("S", XElement.Parse($"<worksheet xmlns=\"{XlsxFixture.MainNamespace}\"><sheetData/><dimension ref=\"A1:B2\"/></worksheet>"), () => throw new InvalidOperationException(), XlsxStyles.Default);

        Assert.IsNull(sheet.MaxRow);
    }

    [TestMethod]
    [DataRow("<worksheet/>", null, DisplayName = "Neither a dimension nor sheetData")]
    [DataRow("<worksheet><dimension/><dimension ref=\"\"/><dimension ref=\"A1:B2\"/></worksheet>", 2, DisplayName = "if dim: passes over an empty ref")]
    public void Constructor_DimensionElements_AreReadAsParseDimensionsDoes(string xml, int? maxRow)
    {
        XlsxWorksheet sheet = new("S", XElement.Parse(xml.Replace("<worksheet", $"<worksheet xmlns=\"{XlsxFixture.MainNamespace}\"", StringComparison.Ordinal)), () => throw new InvalidOperationException(), XlsxStyles.Default);

        Assert.AreEqual(maxRow, sheet.MaxRow);
    }
    [TestMethod]
    public void IterRows_KnownSize_FillsMissingRowsAndCells()
    {
        XlsxWorksheet sheet = Sheet("A1:C4", "<row r=\"1\"><c r=\"B1\"><v>1</v></c><c r=\"E1\"><v>9</v></c></row><row r=\"3\"><c r=\"A3\"><v>3</v></c></row>");

        Assert.AreEqual(".,1,.|.,.,.|3,.,.", Render(sheet.IterRows(1, null)));
        Assert.AreEqual(".,.,.|3,.,.", Render(sheet.IterRows(0, 0).Skip(1)));
    }

    [TestMethod]
    public void IterRows_MaxRowBeforeTheLastRow_StopsThere()
    {
        XlsxWorksheet sheet = Sheet("A1:A3", "<row r=\"1\"><c><v>1</v></c></row><row r=\"3\"><c><v>3</v></c></row>");

        Assert.AreEqual("1", Render(sheet.IterRows(1, 1)));
        Assert.AreEqual(".", Render(sheet.IterRows(2, 2)));
        Assert.AreEqual(string.Empty, Render(sheet.IterRows(4, 4)));
    }

    [TestMethod]
    public void IterRows_UnknownSize_RowsAsWideAsTheirLastCell()
    {
        XlsxWorksheet sheet = Sheet(null, "<row r=\"2\"><c r=\"B2\"><v>1</v></c></row><row r=\"3\"/><row r=\"4\"><c r=\"A4\"><v>4</v></c></row>");

        Assert.AreEqual("|.,1||4", Render(sheet.IterRows(1, null)));
    }

    [TestMethod]
    public void CalculateDimension_Cells_TakesTheLastRowAndWidestRow()
    {
        XlsxWorksheet sheet = Sheet("A1", "<row r=\"1\"><c r=\"C1\"><v>1</v></c></row><row r=\"2\"><c r=\"A2\"><v>2</v></c></row><row r=\"3\"/>");

        sheet.ResetDimensions();
        sheet.CalculateDimension();

        Assert.AreEqual((3, 2), (sheet.MaxColumn, sheet.MaxRow));
    }

    [TestMethod]
    public void CalculateDimension_NoCells_LeavesTheSizeUnknown()
    {
        XlsxWorksheet sheet = Sheet("A1", "<row r=\"1\"/>");

        sheet.ResetDimensions();
        sheet.CalculateDimension();

        Assert.AreEqual((null, null), (sheet.MaxColumn, sheet.MaxRow));
    }
}
