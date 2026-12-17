namespace Snip.Csvkit.Agate.Types.Values;

/// <summary>
/// agate's <c>DEFAULT_NULL_VALUES</c> (<c>agate/data_types/base.py</c>, line 4) and the list csvkit
/// 2.2.0 hands every data type (<c>csvkit/cli.py</c>, <c>CSVKitUtility.get_column_types</c>, lines 352-358).
/// </summary>
public static class AgateNullValues
{
    /// <summary>Gets <c>DEFAULT_NULL_VALUES</c>: <c>('', 'na', 'n/a', 'none', 'null', '.')</c>.</summary>
    public static IReadOnlyList<string> Default { get; } = [string.Empty, "na", "n/a", "none", "null", "."];

    /// <summary>
    /// Ports <c>get_column_types</c>' <c>null_values</c>: empty under <c>--blanks</c>, otherwise
    /// <see cref="Default"/>, with every <c>--null-value</c> appended in order.
    /// </summary>
    /// <param name="blanks">Whether <c>--blanks</c> was given.</param>
    /// <param name="nullValues">The <c>--null-value</c> arguments.</param>
    /// <returns>The null values for every data type.</returns>
    public static IReadOnlyList<string> FromCsvkitArguments(bool blanks, IEnumerable<string> nullValues)
    {
        ArgumentNullException.ThrowIfNull(nullValues);
        List<string> values = blanks ? [] : [.. Default];
        values.AddRange(nullValues);
        return values;
    }
}
