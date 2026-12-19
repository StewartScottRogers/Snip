using System.Globalization;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Csvstat.Formatting;

namespace Snip.Csvkit.Csvstat.Reports;

/// <summary>csvstat's plain-text reports: <c>print_stats</c> and <c>print_one</c> (<c>csvkit/utilities/csvstat.py</c> lines 247-329).</summary>
public static class CsvstatTextReport
{
    /// <summary>
    /// Ports <c>print_stats</c>: per column <c>"%3i. \"%s\"\n\n"</c>, then each statistic that is not <c>None</c> as a tab,
    /// the label padded to the widest, a space and the value (the frequent values one per line, a number's through
    /// <c>format_decimal</c>), a blank line; then <c>Row count: </c>.
    /// </summary>
    /// <param name="table">The table.</param>
    /// <param name="columnIds">The columns.</param>
    /// <param name="statistics">Each column's statistics.</param>
    /// <param name="options">The options.</param>
    /// <param name="output">Standard output.</param>
    /// <exception cref="Agate.Csv.PythonException">What <c>format_decimal</c> raises for a frequent number (uncaught there).</exception>
    public static void PrintStats(AgateTable table, IReadOnlyList<int> columnIds, IReadOnlyDictionary<int, IReadOnlyDictionary<string, object?>> statistics, CsvstatOptions options, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(table);
        ArgumentNullException.ThrowIfNull(columnIds);
        ArgumentNullException.ThrowIfNull(statistics);
        ArgumentNullException.ThrowIfNull(output);
        foreach (int columnId in columnIds)
        {
            output.Write(string.Create(CultureInfo.InvariantCulture, $"{columnId + 1,3}. \"{table.ColumnNames[columnId]}\"\n\n"));
            foreach (CsvstatOperation operation in CsvstatOperations.All)
            {
                PrintStatistic(operation, statistics[columnId][operation.Name], table.ColumnTypes[columnId] is AgateNumber, options, output);
            }

            output.Write('\n');
        }

        output.Write(string.Create(CultureInfo.InvariantCulture, $"Row count: {table.Rows.Count}\n"));
    }

    /// <summary>
    /// Ports <c>print_one</c>: <c>"%3i. %s: %s\n"</c> with the column's number and name, or the bare value when
    /// <paramref name="label"/> is false; the frequent values as <c>{ "value": count, ... }</c>.
    /// </summary>
    /// <param name="table">The table.</param>
    /// <param name="columnId">The column.</param>
    /// <param name="operation">The operation.</param>
    /// <param name="label">Whether to label the line.</param>
    /// <param name="options">The options.</param>
    /// <param name="output">Standard output.</param>
    public static void PrintOne(AgateTable table, int columnId, CsvstatOperation operation, bool label, CsvstatOptions options, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(table);
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(output);
        object? statistic = CsvstatStatistics.Calculate(table, columnId, operation, options);
        string text = statistic is IReadOnlyList<CsvstatFrequentValue> frequencies
            ? "{ " + string.Join(", ", frequencies.Select(row => string.Create(CultureInfo.InvariantCulture, $"\"{CsvstatValueText.Str(row.Value)}\": {row.Count}"))) + " }"
            : CsvstatValueText.Str(statistic);
        output.Write(label ? string.Create(CultureInfo.InvariantCulture, $"{columnId + 1,3}. {table.ColumnNames[columnId]}: {text}\n") : text + "\n");
    }

    private static void PrintStatistic(CsvstatOperation operation, object? value, bool numberColumn, CsvstatOptions options, TextWriter output)
    {
        if (value is null)
        {
            return;
        }

        string label = operation.Label.PadRight(CsvstatOperations.LabelWidth);
        if (value is IReadOnlyList<CsvstatFrequentValue> frequencies)
        {
            PrintFrequencies(label, frequencies, numberColumn, options, output);
            return;
        }

        output.Write($"\t{label} {StatisticText(operation.Name, value)}\n");
    }

    /// <summary>csvstat.py lines 280-294: <c>nulls</c> notes that nulls are excluded, <c>len</c> counts characters.</summary>
    private static string StatisticText(string name, object value) => name switch
    {
        "nulls" when value is true => "True (excluded from calculations)",
        "len" => CsvstatValueText.Str(value) + " characters",
        _ => CsvstatValueText.Str(value),
    };

    /// <summary>csvstat.py lines 296-316: the first line labelled, the rest under a blank label, a finite number formatted.</summary>
    private static void PrintFrequencies(string label, IReadOnlyList<CsvstatFrequentValue> frequencies, bool numberColumn, CsvstatOptions options, TextWriter output)
    {
        for (int index = 0; index < frequencies.Count; index++)
        {
            output.Write(index == 0 ? $"\t{label} " : "\t" + new string(' ', CsvstatOperations.LabelWidth) + " ");
            object? value = frequencies[index].Value;
            string text = numberColumn && CsvstatStatistics.IsFiniteDecimal(value)
                ? PythonLocaleFormat.FormatDecimal((PythonDecimal)value!, options.DecimalFormat, options.NoGroupingSeparator)
                : CsvstatValueText.Str(value);
            output.Write(string.Create(CultureInfo.InvariantCulture, $"{text} ({frequencies[index].Count}x)\n"));
        }
    }
}
