namespace Snip.Csvkit.Csvgrep;

/// <summary>
/// csvkit 2.2.0's <c>FilteringCSVReader</c> as csvgrep builds it (<c>csvkit/grep.py</c>, <c>header=False</c>):
/// one test per searched column; a row passes when every test passes, or with <c>any_match</c> when any does,
/// and <c>inverse</c> turns the answer over. A cell past the end of a short row is tested as <c>''</c>.
/// </summary>
public sealed class RowFilter
{
    private readonly IReadOnlyList<int> columnIds;
    private readonly Func<string, bool>? test;
    private readonly bool anyMatch;
    private readonly bool inverse;

    /// <summary>Creates the filter.</summary>
    /// <param name="columnIds">The searched column positions; repeats collapse as the keys of Python's <c>dict</c> do.</param>
    /// <param name="test">The test each searched cell goes through, or <see langword="null"/> when the pattern is false in Python
    /// (an empty <c>-m</c> or <c>-r</c>), which <c>standardize_patterns</c> drops, so no column is tested.</param>
    /// <param name="anyMatch">The <c>-a</c>/<c>--any-match</c> flag.</param>
    /// <param name="inverse">The <c>-i</c>/<c>--invert-match</c> flag.</param>
    public RowFilter(IReadOnlyList<int> columnIds, Func<string, bool>? test, bool anyMatch, bool inverse)
    {
        ArgumentNullException.ThrowIfNull(columnIds);
        this.columnIds = test is null ? [] : [.. columnIds.Distinct()];
        this.test = test;
        this.anyMatch = anyMatch;
        this.inverse = inverse;
    }

    /// <summary><c>FilteringCSVReader.__next__</c>: the rows that pass, read lazily.</summary>
    /// <param name="rows">The data rows.</param>
    /// <returns>The rows that pass.</returns>
    public IEnumerable<IReadOnlyList<object?>> Filter(IEnumerable<IReadOnlyList<object?>> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        return rows.Where(Passes);
    }

    /// <summary><c>FilteringCSVReader.test_row</c> (grep.py lines 63-80).</summary>
    /// <param name="row">The row.</param>
    /// <returns>Whether the row passes.</returns>
    public bool Passes(IReadOnlyList<object?> row)
    {
        ArgumentNullException.ThrowIfNull(row);
        foreach (int columnId in columnIds)
        {
            string value = columnId < row.Count ? (string)row[columnId]! : string.Empty;
            bool result = test!(value);
            if (result == anyMatch)
            {
                return anyMatch != inverse;
            }
        }

        return anyMatch == inverse;
    }
}
