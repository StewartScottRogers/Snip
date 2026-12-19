using System.Numerics;
using System.Xml.Linq;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.In2csv.Excel;
using Snip.Csvkit.In2csv.Table;

namespace Snip.Csvkit.In2csv.UnitTests.Excel;

/// <summary>openpyxl 3.1.5's <c>parse_row</c> and <c>parse_cell</c> with <c>data_only=True</c> (<c>openpyxl/worksheet/_reader.py</c>).</summary>
[TestClass]
public sealed class XlsxCellReaderTests
{
    private static XlsxCellReader Reader(StringWriter error) =>
        new(["zero", "one"], XlsxStyles.Read(XElement.Parse(XlsxFixture.Styles), new AgateWarnings(error, false)), OpenpyxlDates.WindowsEpoch, new AgateWarnings(error, false));

    private static XElement Row(string xml) => XElement.Parse($"<row xmlns=\"{XlsxFixture.MainNamespace}\" {xml}</row>");

    private static object? Value(string cell)
    {
        using StringWriter error = new();
        return Reader(error).ReadRow(Row(">" + cell)).Cells[0].Value;
    }

    [TestMethod]
    public void ReadRow_NoNumbers_CountsRowsAndColumns()
    {
        using StringWriter error = new();
        XlsxCellReader reader = Reader(error);

        (int first, List<XlsxCell> cells) = reader.ReadRow(Row("><c><v>1</v></c><c s=\"\"><v>2</v></c>"));
        (int second, _) = reader.ReadRow(Row("r=\"5.0\">"));
        (int third, List<XlsxCell> moved) = reader.ReadRow(Row("><c r=\"C9\"><v>3</v></c><c><v>4</v></c>"));

        Assert.AreEqual(1, first);
        Assert.AreEqual((1, 1, 2), (cells[0].Row, cells[0].Column, cells[1].Column));
        Assert.AreEqual(5, second);
        Assert.AreEqual(6, third);
        Assert.AreEqual((9, 3, 4), (moved[0].Row, moved[0].Column, moved[1].Column));
    }

    [TestMethod]
    [DataRow("r=\"2.5\">", "2.5 is not a valid row number", DisplayName = "A row number with a fraction (line 293)")]
    [DataRow("r=\"x\">", "could not convert string to float: 'x'", DisplayName = "A row number that is not a number")]
    public void ReadRow_InvalidRowNumber_RaisesValueError(string attributes, string expected)
    {
        using StringWriter error = new();

        Assert.AreEqual(expected, Assert.ThrowsExactly<PythonException>(() => Reader(error).ReadRow(Row(attributes))).Message);
    }

    [TestMethod]
    public void ReadCell_Types_AreOpenpyxlsValues()
    {
        Assert.AreEqual(new BigInteger(12), Value("<c><v>12</v></c>"));
        Assert.AreEqual(1.5, Value("<c><v>1.5</v></c>"));
        Assert.AreEqual(100.0, Value("<c><v>1e2</v></c>"));
        Assert.AreEqual(2000.0, Value("<c><v>2E3</v></c>"));
        Assert.AreEqual("one", Value("<c t=\"s\"><v>1</v></c>"));
        Assert.AreEqual("one", Value("<c t=\"s\"><v>-1</v></c>"));
        Assert.AreEqual(true, Value("<c t=\"b\"><v>2</v></c>"));
        Assert.AreEqual(false, Value("<c t=\"b\"><v>0</v></c>"));
        Assert.AreEqual("2023-01-02", In2csvValueStr.Str(Value("<c t=\"d\"><v>2023-01-02</v></c>")));
        Assert.AreEqual("#DIV/0!", Value("<c t=\"e\"><v>#DIV/0!</v></c>"));
        Assert.AreEqual("text", Value("<c t=\"str\"><v>text</v></c>"));
        Assert.IsNull(Value("<c t=\"inlineStr\"/>"));
        Assert.IsNull(Value("<c><v></v></c>"));
        Assert.IsNull(Value("<c><f>A1</f></c>"));
        Assert.AreEqual("1 day, 12:00:00", In2csvValueStr.Str(Value("<c s=\"4\"><v>1.5</v></c>")));
    }

    [TestMethod]
    [DataRow("<c t=\"s\"><v>2</v></c>", "IndexError", "list index out of range", DisplayName = "A shared string past the table")]
    [DataRow("<c t=\"s\"><v>-3</v></c>", "IndexError", "list index out of range", DisplayName = "A shared string before the table")]
    [DataRow("<c><v>12a</v></c>", "ValueError", "invalid literal for int() with base 10: '12a'", DisplayName = "_cast_number: int()")]
    [DataRow("<c><v>1.2.3</v></c>", "ValueError", "could not convert string to float: '1.2.3'", DisplayName = "_cast_number: float()")]
    [DataRow("<c s=\"x\"><v>1</v></c>", "ValueError", "invalid literal for int() with base 10: 'x'", DisplayName = "A style that is not a number")]
    public void ReadCell_Invalid_Raises(string cell, string type, string message)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => Value(cell));

        Assert.AreEqual(type, error.TypeName);
        Assert.AreEqual(message, error.Message);
    }

    [TestMethod]
    [DataRow("<c r=\"B2\" s=\"1\"><v>1E10</v></c>", "B2", "10000000000.0", DisplayName = "A float out of range")]
    [DataRow("<c s=\"1\"><v>99999999</v></c>", "None", "99999999", DisplayName = "An int, no coordinate")]
    public void ReadCell_DateOutOfRange_WarnsAndIsAnError(string cell, string coordinate, string serial)
    {
        using StringWriter error = new();

        object? value = Reader(error).ReadRow(Row(">" + cell)).Cells[0].Value;

        Assert.AreEqual("#VALUE!", value);
        Assert.AreEqual($"openpyxl/worksheet/_reader.py:223: UserWarning: Cell {coordinate} is marked as a date but the serial value {serial} is outside the limits for dates. The cell will be treated as an error.\n  warn(msg)\n", error.ToString());
    }
}
