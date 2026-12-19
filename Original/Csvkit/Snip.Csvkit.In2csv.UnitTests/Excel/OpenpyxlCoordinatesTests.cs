using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.In2csv.Excel;

namespace Snip.Csvkit.In2csv.UnitTests.Excel;

/// <summary>openpyxl 3.1.5's <c>coordinate_to_tuple</c>, <c>range_boundaries</c> and <c>column_index_from_string</c>.</summary>
[TestClass]
public sealed class OpenpyxlCoordinatesTests
{
    [TestMethod]
    public void ToTuple_Coordinate_IsRowAndColumn()
    {
        Assert.AreEqual((3, 2), OpenpyxlCoordinates.ToTuple("B3"));
        Assert.AreEqual((12, 28), OpenpyxlCoordinates.ToTuple("ab12"));
    }

    [TestMethod]
    [DataRow("ABC", "invalid literal for int() with base 10: 'C'", DisplayName = "No digits: the last character is the row")]
    [DataRow("1", "'' is not a valid column name. Column names are from A to ZZZ", DisplayName = "No letters")]
    [DataRow("ABCD1", "'ABCD' is not a valid column name. Column names are from A to ZZZ", DisplayName = "Four letters")]
    [DataRow("A$1", "'A$' is not a valid column name. Column names are from A to ZZZ", DisplayName = "Not a letter")]
    public void ToTuple_Invalid_RaisesValueError(string coordinate, string expected)
    {
        Assert.AreEqual(expected, Assert.ThrowsExactly<PythonException>(() => OpenpyxlCoordinates.ToTuple(coordinate)).Message);
    }

    [TestMethod]
    public void ColumnIndex_Zzz_IsTheLastColumn()
    {
        Assert.AreEqual(18278, OpenpyxlCoordinates.ColumnIndex("ZZZ"));
    }

    [TestMethod]
    [DataRow("A1:C3", 1, 1, 3, 3, DisplayName = "A range")]
    [DataRow("$B$2", 2, 2, 2, 2, DisplayName = "One absolute cell")]
    [DataRow("A:C", 1, null, 3, null, DisplayName = "Columns only")]
    [DataRow("2:4", null, 2, null, 4, DisplayName = "Rows only")]
    public void RangeBoundaries_Range_IsItsBoundaries(string range, int? minColumn, int? minRow, int? maxColumn, int? maxRow)
    {
        Assert.AreEqual((minColumn, minRow, maxColumn, maxRow), OpenpyxlCoordinates.RangeBoundaries(range));
    }

    [TestMethod]
    [DataRow("A1:B", DisplayName = "A row on one side only")]
    [DataRow("A1:", DisplayName = "An empty end")]
    [DataRow("A1:B2:C3", DisplayName = "Two colons")]
    [DataRow("A1!", DisplayName = "A stray character")]
    [DataRow("A1:B!", DisplayName = "A stray character at the end")]
    public void RangeBoundaries_Invalid_RaisesValueError(string range)
    {
        Assert.AreEqual($"{range} is not a valid coordinate or range", Assert.ThrowsExactly<PythonException>(() => OpenpyxlCoordinates.RangeBoundaries(range)).Message);
    }
}
