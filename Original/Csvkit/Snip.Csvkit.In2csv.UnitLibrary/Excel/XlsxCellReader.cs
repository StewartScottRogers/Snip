using System.Numerics;
using System.Xml.Linq;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Arguments.Input;
using Snip.Csvkit.In2csv.Table;

namespace Snip.Csvkit.In2csv.Excel;

/// <summary>
/// openpyxl 3.1.5's <c>WorkSheetParser.parse_row</c> and <c>parse_cell</c> (<c>openpyxl/worksheet/_reader.py</c>
/// lines 183-245 and 285-306) with <c>data_only=True</c>: a formula's cached value, a number as an int or a float (a
/// date, time or duration in a date format), a shared or inline string, a bool, an ISO 8601 date, or the text of
/// an error.
/// </summary>
/// <param name="sharedStrings">The workbook's shared strings.</param>
/// <param name="styles">The workbook's styles.</param>
/// <param name="epoch">The workbook's epoch.</param>
/// <param name="warnings">Where Python's warnings go.</param>
internal sealed class XlsxCellReader(IReadOnlyList<string> sharedStrings, XlsxStyles styles, DateTime epoch, AgateWarnings warnings)
{
    private static readonly AgateWarningSite DateOutOfRange = new("openpyxl/worksheet/_reader.py", 223, "warn(msg)");

    private int rowCounter;
    private int columnCounter;

    /// <summary><c>parse_row</c>: the row's number (its <c>r</c>, or one past the last) and every child parsed as a cell.</summary>
    /// <param name="row">The <c>row</c> element.</param>
    /// <returns>The row number and its cells.</returns>
    /// <exception cref="PythonException"><c>ValueError</c> for a row number that is not a whole number.</exception>
    public (int Index, List<XlsxCell> Cells) ReadRow(XElement row)
    {
        string? number = (string?)row.Attribute("r");
        rowCounter = number is null ? rowCounter + 1 : RowNumber(number);
        columnCounter = 0;
        return (rowCounter, [.. row.Elements().Select(ReadCell)]);
    }

    /// <summary>Lines 288-295: <c>int(r)</c>, else a float that is a whole number.</summary>
    private static int RowNumber(string number)
    {
        if (PythonNumberText.ParseInteger(number) is { } integer)
        {
            return (int)BigInteger.Clamp(integer, int.MinValue, int.MaxValue);
        }

        double value = PythonNumberText.ParseFloat(number) ?? throw new PythonException("ValueError", $"could not convert string to float: {PythonStrings.Repr(number)}");
        return double.IsInteger(value) ? (int)value : throw new PythonException("ValueError", $"{number} is not a valid row number");
    }

    private XlsxCell ReadCell(XElement element)
    {
        string dataType = (string?)element.Attribute("t") ?? "n";
        string? coordinate = (string?)element.Attribute("r");
        int styleId = StyleId(element);
        string? text = dataType == "inlineStr" ? null : ValueText(element);
        MoveTo(coordinate);
        return new XlsxCell(rowCounter, columnCounter, Value(dataType, text, element, styleId, coordinate), styleId);
    }

    /// <summary>Lines 144-150: a cell with a coordinate moves the counters there, one without moves one column on.</summary>
    private void MoveTo(string? coordinate)
    {
        if (string.IsNullOrEmpty(coordinate))
        {
            columnCounter++;
            return;
        }

        (rowCounter, columnCounter) = OpenpyxlCoordinates.ToTuple(coordinate);
    }

    private static int StyleId(XElement element)
    {
        string? style = (string?)element.Attribute("s");
        return string.IsNullOrEmpty(style) ? 0 : XlsxXml.ParseInteger(style);
    }

    /// <summary>The <c>v</c> child's text, None when it is missing or empty.</summary>
    private static string? ValueText(XElement element)
    {
        string? text = element.Element(XlsxXml.Main + "v")?.Value;
        return string.IsNullOrEmpty(text) ? null : text;
    }

    private object? Value(string dataType, string? text, XElement element, int styleId, string? coordinate)
    {
        if (text is null)
        {
            XElement? inline = dataType == "inlineStr" ? element.Element(XlsxXml.Main + "is") : null;
            return inline is null ? null : XlsxText.Content(inline);
        }

        return dataType switch
        {
            "n" => Number(text, styleId, coordinate),
            "s" => SharedString(text),
            "b" => !XlsxNumber(text).IsZero,
            "d" => OpenpyxlDates.FromIso8601(text),
            _ => text,
        };
    }

    /// <summary>Lines 211-225: <c>_cast_number</c>, then <c>from_excel</c> in a date format, a warning and <c>#VALUE!</c> when out of range.</summary>
    private object Number(string text, int styleId, string? coordinate)
    {
        object number = CastNumber(text);
        if (!styles.IsDate(styleId))
        {
            return number;
        }

        double serial = number is BigInteger integer ? (double)integer : (double)number;
        object? value = OpenpyxlDates.FromExcel(serial, epoch, styles.IsTimeDelta(styleId));
        if (value is null)
        {
            string coordinateText = coordinate ?? "None";
            warnings.Warn(DateOutOfRange, "UserWarning", $"Cell {coordinateText} is marked as a date but the serial value {In2csvValueStr.Str(number)} is outside the limits for dates. The cell will be treated as an error.");
            return "#VALUE!";
        }

        return value;
    }

    /// <summary><c>_cast_number</c> (lines 75-79): a float when the text has a period or an exponent, else an int.</summary>
    private static object CastNumber(string text)
    {
        if (text.Contains('.', StringComparison.Ordinal) || text.Contains('E', StringComparison.Ordinal) || text.Contains('e', StringComparison.Ordinal))
        {
            return PythonNumberText.ParseFloat(text) ?? throw new PythonException("ValueError", $"could not convert string to float: {PythonStrings.Repr(text)}");
        }

        return XlsxNumber(text);
    }

    private static BigInteger XlsxNumber(string text) =>
        PythonNumberText.ParseInteger(text) ?? throw new PythonException("ValueError", $"invalid literal for int() with base 10: {PythonStrings.Repr(text)}");

    /// <summary>Line 228: <c>shared_strings[int(value)]</c>, a negative index counting from the end.</summary>
    private string SharedString(string text)
    {
        BigInteger index = XlsxNumber(text);
        BigInteger position = index < 0 ? index + sharedStrings.Count : index;
        return position >= 0 && position < sharedStrings.Count
            ? sharedStrings[(int)position]
            : throw new PythonException("IndexError", "list index out of range");
    }
}
