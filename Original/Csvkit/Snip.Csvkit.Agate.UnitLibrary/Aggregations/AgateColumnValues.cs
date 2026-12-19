using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;

namespace Snip.Csvkit.Agate.Aggregations;

/// <summary>
/// agate 1.14.2's <c>Column</c> value views (<c>agate/columns.py</c> lines 99-131) and the <c>min</c> and <c>max</c>
/// builtins agate's aggregations call on them.
/// </summary>
public static class AgateColumnValues
{
    /// <summary><c>values()</c>: the column's values in row order, <see langword="null"/> for <c>None</c>.</summary>
    /// <param name="table">The table.</param>
    /// <param name="columnIndex">The column.</param>
    /// <returns>The values.</returns>
    public static IReadOnlyList<object?> Values(AgateTable table, int columnIndex)
    {
        ArgumentNullException.ThrowIfNull(table);
        return [.. table.Rows.Select(row => row[columnIndex])];
    }

    /// <summary><c>values_without_nulls()</c>.</summary>
    /// <param name="table">The table.</param>
    /// <param name="columnIndex">The column.</param>
    /// <returns>The values that are not <c>None</c>.</returns>
    public static IReadOnlyList<object> WithoutNulls(AgateTable table, int columnIndex) =>
        [.. Values(table, columnIndex).OfType<object>()];

    /// <summary>
    /// <c>values_without_nulls_sorted()</c>: <c>sorted</c> (stable) as Python compares the values; a NaN among two or
    /// more values raises <c>InvalidOperation</c>, as each takes part in some comparison.
    /// </summary>
    /// <param name="table">The table.</param>
    /// <param name="columnIndex">The column.</param>
    /// <returns>The sorted values.</returns>
    /// <exception cref="PythonException">What Python's comparison of two values raises.</exception>
    public static IReadOnlyList<object> WithoutNullsSorted(AgateTable table, int columnIndex) =>
        StableMergeSort.Sort(WithoutNulls(table, columnIndex), AgateSortKeyComparer.CompareValues);

    /// <summary>
    /// Python's <c>min(values)</c> (<paramref name="direction"/> -1) or <c>max(values)</c> (1): the first value no
    /// other value passes, comparing each later value against the one kept.
    /// </summary>
    /// <param name="values">The values, at least one.</param>
    /// <param name="direction">-1 for <c>min</c>, 1 for <c>max</c>.</param>
    /// <returns>The extreme value.</returns>
    /// <exception cref="PythonException">What Python's comparison of two values raises.</exception>
    public static object Extreme(IReadOnlyList<object> values, int direction)
    {
        ArgumentNullException.ThrowIfNull(values);
        object kept = values[0];
        foreach (object value in values.Skip(1))
        {
            if (Math.Sign(AgateSortKeyComparer.CompareValues(value, kept)) == direction)
            {
                kept = value;
            }
        }

        return kept;
    }
}
