using System.Numerics;
using Snip.Csvkit.Agate.Aggregations;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Csvstat.Formatting;

namespace Snip.Csvkit.Csvstat;

/// <summary>
/// csvstat's <c>_calculate_stat</c> and <c>calculate_stats</c> (<c>csvkit/utilities/csvstat.py</c> lines 224-272) and
/// the <c>get_type</c>, <c>get_unique</c> and <c>get_freq</c> functions (lines 371-384).
/// </summary>
public static class CsvstatStatistics
{
    /// <summary>Ports <c>calculate_stats</c>: every operation for one column, by name.</summary>
    /// <param name="table">The table.</param>
    /// <param name="columnIndex">The column.</param>
    /// <param name="options">The options.</param>
    /// <returns>Each operation's result, <see langword="null"/> where it is <c>None</c>.</returns>
    public static IReadOnlyDictionary<string, object?> CalculateAll(AgateTable table, int columnIndex, CsvstatOptions options) =>
        CsvstatOperations.All.ToDictionary(operation => operation.Name, operation => Calculate(table, columnIndex, operation, options));

    /// <summary>
    /// Ports <c>_calculate_stat</c>: the <c>get_&lt;name&gt;</c> function, or <c>table.aggregate</c> of the aggregation
    /// with a finite decimal passed through <c>format_decimal</c> unless <c>--json</c>; any exception gives <c>None</c>.
    /// </summary>
    /// <param name="table">The table.</param>
    /// <param name="columnIndex">The column.</param>
    /// <param name="operation">The operation.</param>
    /// <param name="options">The options.</param>
    /// <returns>The result, or <see langword="null"/>.</returns>
    public static object? Calculate(AgateTable table, int columnIndex, CsvstatOperation operation, CsvstatOptions options)
    {
        ArgumentNullException.ThrowIfNull(table);
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(options);
        try
        {
            return operation.Name switch
            {
                "type" => TypeName(table, columnIndex),
                "unique" => UniqueCount(table, columnIndex),
                "freq" => Frequencies(table, columnIndex, options.FrequencyCount),
                _ => Aggregate(table, operation.CreateAggregation!(columnIndex), options),
            };
        }
        catch (PythonException)
        {
            return null;
        }
    }

    /// <summary><c>isinstance(value, Decimal) and value.is_finite()</c> (csvstat.py lines 224-225).</summary>
    /// <param name="value">The value.</param>
    /// <returns>Whether it is a finite decimal.</returns>
    public static bool IsFiniteDecimal(object? value) => value is PythonDecimal { Kind: PythonDecimalKind.Finite };

    /// <summary><c>get_type</c>: the column's data type's class name (<c>Number</c>, <c>Text</c>, <c>Boolean</c>, <c>Date</c>, <c>DateTime</c>, <c>TimeDelta</c>).</summary>
    /// <param name="table">The table.</param>
    /// <param name="columnIndex">The column.</param>
    /// <returns>The name.</returns>
    public static string TypeName(AgateTable table, int columnIndex)
    {
        ArgumentNullException.ThrowIfNull(table);
        return table.ColumnTypes[columnIndex].GetType().Name["Agate".Length..];
    }

    /// <summary><c>get_unique</c>: <c>len(values_distinct())</c>, the distinct values by Python equality, <c>None</c> included.</summary>
    /// <param name="table">The table.</param>
    /// <param name="columnIndex">The column.</param>
    /// <returns>The count.</returns>
    public static int UniqueCount(AgateTable table, int columnIndex) =>
        AgateColumnValues.Values(table, columnIndex).Select(PythonEqualityKey.For).Distinct().Count();

    /// <summary>
    /// <c>get_freq</c>: <c>Counter(values()).most_common(freq_count)</c>, each value counted under the first value
    /// equal to it, the most frequent first and ties in order of first appearance; none when the count is below 1.
    /// </summary>
    /// <param name="table">The table.</param>
    /// <param name="columnIndex">The column.</param>
    /// <param name="count">How many to keep.</param>
    /// <returns>The frequent values.</returns>
    public static IReadOnlyList<CsvstatFrequentValue> Frequencies(AgateTable table, int columnIndex, BigInteger count)
    {
        List<(object? Value, int Count)> counter = [];
        Dictionary<object, int> positions = [];
        foreach (object? value in AgateColumnValues.Values(table, columnIndex))
        {
            object key = PythonEqualityKey.For(value);
            if (positions.TryGetValue(key, out int position))
            {
                counter[position] = (counter[position].Value, counter[position].Count + 1);
            }
            else
            {
                positions[key] = counter.Count;
                counter.Add((value, 1));
            }
        }

        int kept = (int)BigInteger.Clamp(count, 0, counter.Count);
        return [.. counter.OrderByDescending(entry => entry.Count).Take(kept).Select(entry => new CsvstatFrequentValue(entry.Value, entry.Count))];
    }

    private static object? Aggregate(AgateTable table, AgateAggregation aggregation, CsvstatOptions options)
    {
        object? value = aggregation.Aggregate(table);
        return IsFiniteDecimal(value) && !options.JsonOutput
            ? PythonLocaleFormat.FormatDecimal((PythonDecimal)value!, options.DecimalFormat, options.NoGroupingSeparator)
            : value;
    }
}
