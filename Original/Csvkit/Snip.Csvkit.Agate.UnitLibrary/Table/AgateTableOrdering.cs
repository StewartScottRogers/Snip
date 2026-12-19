namespace Snip.Csvkit.Agate.Table;

/// <summary>
/// agate 1.14.2's <c>Table.order_by</c> (<c>agate/table/order_by.py</c>) as csvsort calls it (csvsort.py lines
/// 8-16 and 68-69): Python's stable <c>sorted</c> of the rows by a tuple of key columns, each null replaced by
/// <c>NullOrder</c> and, with <c>-i</c>, each string upper-cased. With <c>reverse</c>, rows with equal keys keep
/// their order, as <c>sorted(..., reverse=True)</c> keeps it.
/// </summary>
public static class AgateTableOrdering
{
    /// <summary>Sorts the table's rows.</summary>
    /// <param name="table">The table.</param>
    /// <param name="key">The zero-based key columns.</param>
    /// <param name="ignoreCase">Whether <c>ignore_case_sort</c> upper-cases string values.</param>
    /// <param name="reverse">Whether to sort in descending order.</param>
    /// <returns>The table with its rows sorted.</returns>
    public static AgateTable OrderBy(AgateTable table, IReadOnlyList<int> key, bool ignoreCase, bool reverse)
    {
        List<object?[]> keys = [.. table.Rows.Select(row => key.Select(column => KeyValue(row[column], ignoreCase)).ToArray())];
        int[] order = [.. Enumerable.Range(0, keys.Count)];
        Comparison<int> comparison = reverse
            ? (left, right) => AgateSortKeyComparer.CompareKeys(keys[right], keys[left])
            : (left, right) => AgateSortKeyComparer.CompareKeys(keys[left], keys[right]);
        int[] sorted = StableMergeSort.Sort(order, comparison);
        return table with { Rows = [.. sorted.Select(index => table.Rows[index])] };
    }

    /// <summary><c>row[n].upper() if isinstance(row[n], str) else row[n]</c>, under <c>-i</c> only.</summary>
    private static object? KeyValue(object? value, bool ignoreCase) =>
        ignoreCase && value is string text ? PythonStrSorting.Upper(text) : value;
}
