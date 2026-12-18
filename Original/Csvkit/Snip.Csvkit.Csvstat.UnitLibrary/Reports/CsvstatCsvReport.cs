using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;

namespace Snip.Csvkit.Csvstat.Reports;

/// <summary>csvstat's <c>--csv</c> report: <c>print_csv</c> (<c>csvkit/utilities/csvstat.py</c> lines 331-343).</summary>
public static class CsvstatCsvReport
{
    /// <summary>
    /// Ports <c>print_csv</c>: agate's <c>DictWriter</c> with the fields <c>column_id</c>, <c>column_name</c> and every
    /// operation, a header, then one row per column, its frequent values joined as <c>str(value)</c> with <c>, </c> and a
    /// missing statistic left empty.
    /// </summary>
    /// <param name="table">The table.</param>
    /// <param name="columnIds">The columns.</param>
    /// <param name="statistics">Each column's statistics.</param>
    /// <param name="output">Standard output.</param>
    public static void Print(AgateTable table, IReadOnlyList<int> columnIds, IReadOnlyDictionary<int, IReadOnlyDictionary<string, object?>> statistics, TextWriter output)
    {
        List<object?> header = ["column_id", "column_name", .. CsvstatOperations.All.Select(operation => operation.Name)];
        AgateCsvDictWriter writer = new(output, header, lineNumbers: false);
        writer.WriteHeader();
        foreach (List<KeyValuePair<string, object?>> row in CsvstatRows.Rows(table, columnIds, statistics))
        {
            writer.WriteRow([.. row.Select(JoinFrequencies)]);
        }
    }

    private static KeyValuePair<object?, object?> JoinFrequencies(KeyValuePair<string, object?> pair) =>
        pair.Value is IReadOnlyList<CsvstatFrequentValue> frequencies
            ? new(pair.Key, string.Join(", ", frequencies.Select(frequency => CsvstatValueText.Str(frequency.Value))))
            : new(pair.Key, pair.Value);
}
