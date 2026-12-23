using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.In2csv.Json;
using Snip.Csvkit.In2csv.Table;

namespace Snip.Csvkit.In2csv.Xls;

/// <summary>
/// agate-excel 0.4.3's <c>Table.from_xls</c> (<c>agateexcel/table_xls.py</c>) over an xlrd workbook: each column's cell
/// types decide how its values are read, then agate infers the first table's types from in2csv's <c>TypeTester</c>.
/// <c>from_xls</c> drops that tester once it is used (line 133), so later tables take the types of their cells.
/// </summary>
internal sealed class XlsTableReader
{
    private static readonly AgateWarningSite TableLocation = new("agateexcel/table_xls.py", 135, "tables[sheet.name] = agate.Table(rows, column_names, column_types, **kwargs)");

    private readonly XlsWorkbook book;
    private readonly XlsReadOptions options;
    private long cellsLeft;
    private long charactersLeft;
    private bool testerUsed;

    private XlsTableReader(XlsWorkbook book, XlsReadOptions options)
    {
        this.book = book;
        this.options = options;
        cellsLeft = options.Limits.Cells;
        charactersLeft = options.Limits.Characters;
    }

    /// <summary><c>from_xls(f, sheet=sheet, ...)</c> for one sheet.</summary>
    /// <param name="book">The workbook.</param>
    /// <param name="sheet">The sheet's name, or <see langword="null"/> for the first sheet.</param>
    /// <param name="options">The other arguments.</param>
    /// <returns>The table.</returns>
    /// <exception cref="PythonException">What xlrd or agate raises.</exception>
    public static AgateTable Read(XlsWorkbook book, string? sheet, XlsReadOptions options) =>
        new XlsTableReader(book, options).ReadSheet(sheet is null ? book.ByIndex(0) : book.ByName(sheet));

    /// <summary>
    /// <c>from_xls(f, sheet=[...], ...)</c>: each sheet's table by its name, a name read twice keeping its first place
    /// and its last table (an <c>OrderedDict</c>).
    /// </summary>
    /// <param name="book">The workbook.</param>
    /// <param name="sheets">Names (<see cref="string"/>) and indexes (<see cref="int"/>).</param>
    /// <param name="options">The other arguments.</param>
    /// <returns>The names and tables, in order.</returns>
    /// <exception cref="PythonException">What xlrd or agate raises.</exception>
    public static List<(string Title, AgateTable Table)> ReadMany(XlsWorkbook book, IEnumerable<object> sheets, XlsReadOptions options)
    {
        XlsTableReader reader = new(book, options);
        List<(string Title, AgateTable Table)> tables = [];
        Dictionary<string, int> places = new(StringComparer.Ordinal);
        foreach (object selector in sheets)
        {
            XlsSheet sheet = selector is int index ? book.ByIndex(index) : book.ByName((string)selector);
            AgateTable table = reader.ReadSheet(sheet);
            if (places.TryAdd(sheet.Name, tables.Count))
            {
                tables.Add((sheet.Name, table));
            }
            else
            {
                tables[places[sheet.Name]] = (sheet.Name, table);
            }
        }

        return tables;
    }

    /// <summary>table_xls.py lines 68-135 for one sheet.</summary>
    private AgateTable ReadSheet(XlsSheet sheet)
    {
        int firstRow = FirstRow(sheet);
        object?[][] rows = CreateRows(sheet, sheet.RowCount - firstRow);
        List<object?> names = [];
        List<AgateDataType> types = [];
        for (int column = 0; column < sheet.ColumnCount; column++)
        {
            types.Add(ReadColumn(sheet, column, firstRow, rows));
            if (options.Header)
            {
                names.Add(ColumnName(sheet, column));
            }
        }

        AgateTable table = testerUsed ? CreateTyped(rows, names, types) : Create(rows, names, options.PossibleTypes);
        testerUsed = true;
        return table;
    }

    private AgateTable Create(IReadOnlyList<object?[]> rows, List<object?> names, IReadOnlyList<AgateDataType> possibleTypes) =>
        AgateTable.Create(rows, names, new AgateTypeTester(types: possibleTypes), options.Warnings, TableLocation, In2csvValueStr.Cast);

    /// <summary><c>agate.Table(rows, column_names, column_types)</c> with a list of types: nothing is inferred.</summary>
    private AgateTable CreateTyped(object?[][] rows, List<object?> names, List<AgateDataType> types)
    {
        IReadOnlyList<string> tableNames = Create([.. rows.Take(1)], names, [new AgateText()]).ColumnNames;
        if (tableNames.Count != types.Count)
        {
            throw new PythonException("ValueError", "column_names and column_types must be the same length.");
        }

        return new AgateTable(tableNames, types, [.. rows.Select(row => CastRow(row, types))]);
    }

    private static List<object?> CastRow(object?[] row, List<AgateDataType> types) =>
        [.. row.Select((value, column) => In2csvValueStr.Cast.Cast(types[column], value))];

    /// <summary><c>col_values</c>'s start row: a negative one counts from the end, and none passes the end.</summary>
    private int FirstRow(XlsSheet sheet)
    {
        int row = options.SkipLines + (options.Header ? 1 : 0);
        return row < 0 ? Math.Max(0, row + sheet.RowCount) : Math.Min(row, sheet.RowCount);
    }

    /// <summary>The table's rows, not yet filled, once the cells they take are within the bound; a sheet with no columns has none.</summary>
    private object?[][] CreateRows(XlsSheet sheet, int count)
    {
        cellsLeft -= (long)count * sheet.ColumnCount;
        if (cellsLeft < 0)
        {
            throw XlsErrors.Memory("the xls file's sheets have more cells than snip allows");
        }

        return [.. Enumerable.Range(0, sheet.ColumnCount == 0 ? 0 : count).Select(_ => new object?[sheet.ColumnCount])];
    }

    /// <summary><c>str(sheet.cell_value(skip_lines, i)) or None</c>.</summary>
    private object? ColumnName(XlsSheet sheet, int column)
    {
        int row = options.SkipLines < 0 ? options.SkipLines + sheet.RowCount : options.SkipLines;
        if (row < 0 || row >= sheet.RowCount)
        {
            throw XlsErrors.Index("list");
        }

        string name = PythonValues.Str(sheet[row, column].Value);
        return name.Length == 0 ? null : name;
    }

    /// <summary>Lines 82-104: fills a column of the rows as its cells' types ask, and gives the agate type they stand for.</summary>
    private AgateDataType ReadColumn(XlsSheet sheet, int column, int firstRow, object?[][] rows)
    {
        HashSet<XlsCellType> types = [.. Enumerable.Range(firstRow, rows.Length).Select(row => sheet[row, column].Type)];
        types.Remove(XlsCellType.Empty);
        XlsCellType columnType = types.Count switch
        {
            0 => XlsCellType.Empty,
            1 => types.Single(),
            _ => XlsCellType.Text,
        };
        bool hasTimes = false;
        for (int index = 0; index < rows.Length; index++)
        {
            object? value = Normalise(sheet[firstRow + index, column], columnType);
            hasTimes |= value is PythonDateTime;
            CountCharacters(value);
            rows[index][column] = value;
        }

        return AgateTypeOf(columnType, hasTimes);
    }

    /// <summary>A shared string is held once but written for each cell that names it, so its characters count each time.</summary>
    private void CountCharacters(object? value)
    {
        charactersLeft -= value is string text ? text.Length : 0;
        if (charactersLeft < 0)
        {
            throw XlsErrors.Memory("the xls file's sheets hold more text than snip allows");
        }
    }

    /// <summary>
    /// <c>EXCEL_TO_AGATE_TYPE</c>, and <c>normalize_dates</c>' flags: a column of dates without times is a <c>Date</c>.
    /// </summary>
    private static AgateDataType AgateTypeOf(XlsCellType type, bool hasTimes) => type switch
    {
        XlsCellType.Number => new AgateNumber(),
        XlsCellType.Date => hasTimes ? new AgateDateTime() : new AgateDate(),
        XlsCellType.Text or XlsCellType.Error => new AgateText(),
        _ => new AgateBoolean(),
    };

    /// <summary>
    /// <c>normalize_booleans</c> for a column of booleans; <c>normalize_dates</c> for each date, whatever the rest of
    /// its column holds; any other value as it is.
    /// </summary>
    private object? Normalise(XlsCell cell, XlsCellType columnType) => (cell.Type, columnType) switch
    {
        (XlsCellType.Date, _) => NormaliseDate((double)cell.Value),
        (XlsCellType.Boolean, XlsCellType.Boolean) => !((BigInteger)cell.Value).IsZero,
        (XlsCellType.Empty, XlsCellType.Boolean or XlsCellType.Date) => null,
        _ => cell.Value,
    };

    /// <summary>Lines 189-207: zero is None, a date at midnight a date, any other a datetime in whole seconds.</summary>
    private object? NormaliseDate(double days)
    {
        if (days == 0)
        {
            return null;
        }

        DateTime value = XlsDates.ToDateTime(days, book.DatesFrom1904);
        DateTime seconds = value.AddTicks(-(value.Ticks % TimeSpan.TicksPerSecond));
        return seconds.TimeOfDay == TimeSpan.Zero ? new PythonDate(DateOnly.FromDateTime(seconds)) : new PythonDateTime(seconds, null);
    }
}
