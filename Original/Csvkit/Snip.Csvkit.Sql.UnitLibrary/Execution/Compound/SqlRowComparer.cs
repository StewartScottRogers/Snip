using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Compound;

/// <summary>Orders rows column by column, each under its own comparer; rows equal in every column are duplicates.</summary>
/// <param name="comparers">One comparer per column.</param>
internal sealed class SqlRowComparer(IReadOnlyList<SqlValueComparer> comparers) : IComparer<IReadOnlyList<SqlValue>>
{
    /// <inheritdoc/>
    public int Compare(IReadOnlyList<SqlValue>? x, IReadOnlyList<SqlValue>? y)
    {
        ArgumentNullException.ThrowIfNull(x);
        ArgumentNullException.ThrowIfNull(y);
        for (int index = 0; index < comparers.Count; index++)
        {
            int order = comparers[index].Compare(x[index], y[index]);
            if (order != 0)
            {
                return order;
            }
        }

        return 0;
    }
}
