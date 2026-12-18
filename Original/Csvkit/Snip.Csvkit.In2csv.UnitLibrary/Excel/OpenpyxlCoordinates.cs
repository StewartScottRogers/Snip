using System.Text.RegularExpressions;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.In2csv.Excel;

/// <summary>openpyxl 3.1.5's <c>openpyxl/utils/cell.py</c>: cell coordinates and ranges such as <c>B3</c> and <c>A1:C4</c>.</summary>
internal static class OpenpyxlCoordinates
{
    /// <summary><c>coordinate_to_tuple</c> (lines 206-215): the text before the first digit is the column, the rest the row.</summary>
    /// <param name="coordinate">The coordinate, not empty.</param>
    /// <returns>The row and column numbers.</returns>
    /// <exception cref="PythonException"><c>ValueError</c> for a row that is not an integer or a column that is not a column name.</exception>
    public static (int Row, int Column) ToTuple(string coordinate)
    {
        int index = 0;
        while (index < coordinate.Length - 1 && !char.IsAsciiDigit(coordinate[index]))
        {
            index++;
        }

        int row = XlsxXml.ParseInteger(coordinate[index..]);
        return (row, ColumnIndex(coordinate[..index]));
    }

    /// <summary>
    /// <c>range_boundaries</c> (lines 139-179): a cell or range's first and last columns and rows, a missing end
    /// taking the start's value, and a missing part <see langword="null"/>.
    /// </summary>
    /// <param name="range">The range, such as <c>A1:C4</c>, <c>A1</c> or <c>A:C</c>.</param>
    /// <returns>The boundaries.</returns>
    /// <exception cref="PythonException"><c>ValueError</c> for text that is not a coordinate or range.</exception>
    public static (int? MinColumn, int? MinRow, int? MaxColumn, int? MaxRow) RangeBoundaries(string range)
    {
        (string? minColumn, string? minRow, string? maxColumn, string? maxRow) = SplitRange(range);
        int? first = minColumn is null ? null : ColumnIndex(minColumn);
        int? top = minRow is null ? null : XlsxXml.ParseInteger(minRow);
        int? last = maxColumn is null ? first : ColumnIndex(maxColumn);
        int? bottom = maxRow is null ? top : XlsxXml.ParseInteger(maxRow);
        return (first, top, last, bottom);
    }

    /// <summary>
    /// <c>column_index_from_string</c> (lines 115-135): up to three letters in either case, read in base 26.
    /// </summary>
    /// <param name="column">The column's letters.</param>
    /// <returns>The column number, 1 to 18278.</returns>
    /// <exception cref="PythonException"><c>ValueError</c> for anything else.</exception>
    public static int ColumnIndex(string column)
    {
        if (!ColumnPattern.IsMatch(column))
        {
            throw new PythonException("ValueError", $"'{column}' is not a valid column name. Column names are from A to ZZZ");
        }

        int index = 0;
        foreach (char letter in column.ToUpperInvariant())
        {
            index = (index * 26) + (letter - 'A' + 1);
        }

        return index;
    }

    /// <summary><c>ABSOLUTE_RE</c> and the check of lines 152-161: the four parts as text.</summary>
    private static (string? MinColumn, string? MinRow, string? MaxColumn, string? MaxRow) SplitRange(string range)
    {
        string[] parts = range.Split(':');
        if (parts.Length > 2)
        {
            throw NotARange(range);
        }

        (string? minColumn, string? minRow) = SplitCell(parts[0], range);
        if (parts.Length == 1)
        {
            return (minColumn, minRow, null, null);
        }

        (string? maxColumn, string? maxRow) = SplitCell(parts[1], range);
        return IsWholeRange(minColumn, minRow, maxColumn, maxRow) ? (minColumn, minRow, maxColumn, maxRow) : throw NotARange(range);
    }

    /// <summary>One side of <c>RANGE_EXPR</c>: <c>[$]?</c> one to three letters, <c>[$]?</c> digits, either optional.</summary>
    private static (string? Column, string? Row) SplitCell(string cell, string range)
    {
        Match match = CellPattern.Match(cell);
        return match.Success ? (Group(match, "column"), Group(match, "row")) : throw NotARange(range);
    }

    private static string? Group(Match match, string name) => match.Groups[name].Success ? match.Groups[name].Value : null;

    private static PythonException NotARange(string range) => new("ValueError", $"{range} is not a valid coordinate or range");

    /// <summary>Lines 152-161: a range needs both columns and both rows, or both columns only, or both rows only.</summary>
    private static bool IsWholeRange(string? minColumn, string? minRow, string? maxColumn, string? maxRow)
    {
        int columns = Count(minColumn, maxColumn);
        int rows = Count(minRow, maxRow);
        return columns != 1 && rows != 1 && columns + rows > 0;
    }

    private static int Count(string? first, string? second) => (first is null ? 0 : 1) + (second is null ? 0 : 1);

    private static readonly Regex ColumnPattern = new(@"^[A-Za-z]{1,3}\z", RegexOptions.CultureInvariant);

    private static readonly Regex CellPattern = new(@"^\$?(?<column>[A-Za-z]{1,3})?\$?(?<row>[0-9]+)?\z", RegexOptions.CultureInvariant);
}
