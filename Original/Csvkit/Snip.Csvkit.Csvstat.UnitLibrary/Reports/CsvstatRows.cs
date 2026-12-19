using Snip.Csvkit.Agate.Table;

namespace Snip.Csvkit.Csvstat.Reports;

/// <summary>csvstat's <c>_rows</c> (<c>csvkit/utilities/csvstat.py</c> lines 353-363).</summary>
public static class CsvstatRows
{
    /// <summary>
    /// Ports <c>_rows</c>: per column a dictionary of <c>column_id</c> (1-based), <c>column_name</c>, then each statistic
    /// that is not <c>None</c>, in <c>OPERATIONS</c> order.
    /// </summary>
    /// <param name="table">The table.</param>
    /// <param name="columnIds">The columns.</param>
    /// <param name="statistics">Each column's statistics.</param>
    /// <returns>The rows, each a list of key and value pairs.</returns>
    public static IEnumerable<List<KeyValuePair<string, object?>>> Rows(AgateTable table, IReadOnlyList<int> columnIds, IReadOnlyDictionary<int, IReadOnlyDictionary<string, object?>> statistics)
    {
        ArgumentNullException.ThrowIfNull(table);
        ArgumentNullException.ThrowIfNull(columnIds);
        ArgumentNullException.ThrowIfNull(statistics);
        foreach (int columnId in columnIds)
        {
            List<KeyValuePair<string, object?>> row = [new("column_id", columnId + 1), new("column_name", table.ColumnNames[columnId])];
            row.AddRange(CsvstatOperations.All
                .Where(operation => statistics[columnId][operation.Name] is not null)
                .Select(operation => new KeyValuePair<string, object?>(operation.Name, statistics[columnId][operation.Name])));
            yield return row;
        }
    }
}
