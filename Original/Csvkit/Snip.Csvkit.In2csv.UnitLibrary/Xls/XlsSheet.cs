namespace Snip.Csvkit.In2csv.Xls;

/// <summary>
/// A worksheet's cells, as xlrd 2.0.2's <c>Sheet</c> holds them without <c>ragged_rows</c>: every row as wide as the
/// widest. Only the cells the file holds take memory, so one cell in the last corner does not.
/// </summary>
/// <param name="name">The sheet's name.</param>
/// <param name="maximumRows">The rows a sheet may have (<c>utter_max_rows</c>).</param>
internal sealed class XlsSheet(string name, int maximumRows)
{
    private const int MaximumColumns = 256;

    private readonly Dictionary<(int Row, int Column), XlsCell> cells = [];

    /// <summary>Gets the sheet's name.</summary>
    public string Name { get; } = name;

    /// <summary>Gets the row count (<c>nrows</c>).</summary>
    public int RowCount { get; private set; }

    /// <summary>Gets the column count (<c>ncols</c>).</summary>
    public int ColumnCount { get; private set; }

    /// <summary>Gets the cell at a position within the counts.</summary>
    /// <param name="row">The row, from 0.</param>
    /// <param name="column">The column, from 0.</param>
    /// <returns>The cell, empty when the file holds none there.</returns>
    public XlsCell this[int row, int column] => cells.GetValueOrDefault((row, column), XlsCell.Empty);

    /// <summary><c>put_cell_unragged</c> (<c>sheet.py</c> lines 714-784): stores a cell, widening the sheet to hold it.</summary>
    /// <param name="row">The row, from 0.</param>
    /// <param name="column">The column, from 0.</param>
    /// <param name="cell">The cell.</param>
    /// <exception cref="Agate.Csv.PythonException"><c>AssertionError</c> outside the rows and columns a sheet may have.</exception>
    public void Put(int row, int column, XlsCell cell)
    {
        if (column >= MaximumColumns || row >= maximumRows)
        {
            throw XlsErrors.Assertion();
        }

        RowCount = Math.Max(RowCount, row + 1);
        ColumnCount = Math.Max(ColumnCount, column + 1);
        cells[(row, column)] = cell;
    }

    /// <summary>A <c>DIMENSIONS</c> record, which comes before the cells, starts the sheet empty.</summary>
    public void Clear()
    {
        RowCount = 0;
        ColumnCount = 0;
        cells.Clear();
    }
}
