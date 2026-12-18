using System.Xml.Linq;

namespace Snip.Csvkit.In2csv.Excel;

/// <summary>
/// openpyxl 3.1.5's <c>ReadOnlyWorksheet</c> (<c>openpyxl/worksheet/_read_only.py</c>): its dimensions as the part's
/// <c>dimension</c> gives them, and its rows as <c>iter_rows</c> returns them, missing rows filled and each row as
/// wide as the dimensions (or as its last cell when they are unknown).
/// </summary>
internal sealed class XlsxWorksheet
{
    private readonly XElement part;
    private readonly Func<XlsxCellReader> createCellReader;
    private List<(int Index, List<XlsxCell> Cells)>? rows;

    /// <summary><c>ReadOnlyWorksheet(...)</c>, which reads the dimensions at once (<c>_get_size</c>).</summary>
    /// <param name="title">The sheet's name.</param>
    /// <param name="part">The worksheet part's root.</param>
    /// <param name="createCellReader">Creates a parser for the part's rows.</param>
    /// <param name="styles">The workbook's styles, for each cell's number format.</param>
    public XlsxWorksheet(string title, XElement part, Func<XlsxCellReader> createCellReader, XlsxStyles styles)
    {
        Title = title;
        Styles = styles;
        this.part = part;
        this.createCellReader = createCellReader;
        (int? _, int? _, MaxColumn, MaxRow) = ReadDimensions(part);
    }

    /// <summary>Gets the sheet's name (<c>title</c>).</summary>
    public string Title { get; }

    /// <summary>Gets the workbook's styles.</summary>
    public XlsxStyles Styles { get; }

    /// <summary>Gets the last column, or <see langword="null"/> when unknown (<c>max_column</c>).</summary>
    public int? MaxColumn { get; private set; }

    /// <summary>Gets the last row, or <see langword="null"/> when unknown (<c>max_row</c>).</summary>
    public int? MaxRow { get; private set; }

    /// <summary><c>reset_dimensions</c>: forgets the dimensions.</summary>
    public void ResetDimensions() => (MaxColumn, MaxRow) = (null, null);

    /// <summary>
    /// <c>calculate_dimension(force=True)</c> after a reset (<c>_calculate_dimension</c>): the last row with a cell and
    /// the widest last cell; a sheet with no cells leaves them unknown, where Python raises <c>UnboundLocalError</c>
    /// and agate-excel passes over it.
    /// </summary>
    public void CalculateDimension()
    {
        int maxColumn = 0;
        XlsxCell? last = null;
        foreach (XlsxCell?[] row in IterRows(1, null))
        {
            if (row.Length > 0)
            {
                last = row[^1]!;
                maxColumn = Math.Max(maxColumn, last.Column);
            }
        }

        if (last is not null)
        {
            (MaxColumn, MaxRow) = (maxColumn, last.Row);
        }
    }

    /// <summary>
    /// <c>iter_rows(min_row=..., max_row=...)</c> through <c>_cells_by_row</c>: from the first column, a zero
    /// <paramref name="minRow"/> read as 1 and a zero or missing <paramref name="maxRow"/> as <see cref="MaxRow"/>
    /// (Python's <c>or</c>); a <see langword="null"/> cell is <c>EMPTY_CELL</c>.
    /// </summary>
    /// <param name="minRow">The first row.</param>
    /// <param name="maxRow">The last row, or <see langword="null"/>.</param>
    /// <returns>The rows.</returns>
    public IEnumerable<XlsxCell?[]> IterRows(int minRow, int? maxRow)
    {
        int first = minRow == 0 ? 1 : minRow;
        int? last = maxRow is null or 0 ? MaxRow : maxRow;
        return CellsByRow(first, MaxColumn, last);
    }

    /// <summary>
    /// <c>_cells_by_row</c> (lines 60-98): empty rows for the numbers no row has, up to <paramref name="maxRow"/>. It is
    /// a generator in openpyxl; every row is parsed already, so a list gives the same rows.
    /// </summary>
    private List<XlsxCell?[]> CellsByRow(int minRow, int? maxColumn, int? maxRow)
    {
        XlsxCell?[] emptyRow = maxColumn is int width ? new XlsxCell?[Math.Max(0, width)] : [];
        List<XlsxCell?[]> result = [];
        int counter = minRow;
        int index = 1;
        foreach ((int rowIndex, List<XlsxCell> cells) in ParsedRows())
        {
            index = rowIndex;
            if (index > maxRow)
            {
                break;
            }

            if (counter <= index)
            {
                result.AddRange(Enumerable.Repeat(emptyRow, index - counter));
                result.Add(Row(cells, maxColumn));
                counter = index + 1;
            }
        }

        result.AddRange(Enumerable.Repeat(emptyRow, TrailingRows(counter, index, maxRow)));
        return result;
    }

    /// <summary>Lines 96-98: when the rows went past <paramref name="maxRow"/>, empty rows from the counter to it.</summary>
    private static int TrailingRows(int counter, int index, int? maxRow) => maxRow is int last && last < index ? Math.Max(0, last - counter + 1) : 0;

    /// <summary><c>_get_row</c> (lines 100-121): as wide as <paramref name="maxColumn"/>, or as the last cell's column.</summary>
    private static XlsxCell?[] Row(List<XlsxCell> cells, int? maxColumn)
    {
        int width = maxColumn is null or 0 ? LastColumn(cells) : maxColumn.Value;
        XlsxCell?[] row = new XlsxCell?[Math.Max(0, width)];
        foreach (XlsxCell cell in cells)
        {
            if (cell.Column <= width)
            {
                row[cell.Column - 1] = cell;
            }
        }

        return row;
    }

    private static int LastColumn(List<XlsxCell> cells) => cells.Count == 0 ? 0 : cells[^1].Column;
    private List<(int Index, List<XlsxCell> Cells)> ParsedRows()
    {
        if (rows is null)
        {
            XlsxCellReader reader = createCellReader();
            rows = [.. part.Descendants(XlsxXml.Main + "row").Select(reader.ReadRow)];
        }

        return rows;
    }

    /// <summary><c>parse_dimensions</c>: the first <c>dimension</c> with a non-empty <c>ref</c> before <c>sheetData</c>, or none.</summary>
    private static (int? MinColumn, int? MinRow, int? MaxColumn, int? MaxRow) ReadDimensions(XElement part)
    {
        foreach (XElement element in part.Descendants())
        {
            if (element.Name == XlsxXml.Main + "sheetData")
            {
                break;
            }

            if (DimensionReference(element) is string reference)
            {
                return OpenpyxlCoordinates.RangeBoundaries(reference);
            }
        }

        return (null, null, null, null);
    }

    /// <summary>A <c>dimension</c> element's <c>ref</c>; <c>if dim:</c> passes over a missing or empty one.</summary>
    private static string? DimensionReference(XElement element) =>
        element.Name == XlsxXml.Main + "dimension" && element.Attribute("ref")?.Value is { Length: > 0 } reference ? reference : null;
}
