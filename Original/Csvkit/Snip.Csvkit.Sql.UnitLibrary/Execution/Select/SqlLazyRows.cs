using System.Collections;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>
/// A table's rows, listed when first read: a SELECT that finds its rows by key needs no list, which a table that changes between
/// such SELECTs would otherwise make each time. They are to be read before the table changes, as a SELECT reads them.
/// </summary>
/// <param name="read">Lists the rows.</param>
internal sealed class SqlLazyRows(Func<IReadOnlyList<IReadOnlyList<SqlValue>>> read) : IReadOnlyList<IReadOnlyList<SqlValue>>
{
    private readonly Lazy<IReadOnlyList<IReadOnlyList<SqlValue>>> rows = new(read, false);

    /// <inheritdoc/>
    public int Count => rows.Value.Count;

    /// <inheritdoc/>
    public IReadOnlyList<SqlValue> this[int index] => rows.Value[index];

    /// <inheritdoc/>
    public IEnumerator<IReadOnlyList<SqlValue>> GetEnumerator() => rows.Value.GetEnumerator();

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
