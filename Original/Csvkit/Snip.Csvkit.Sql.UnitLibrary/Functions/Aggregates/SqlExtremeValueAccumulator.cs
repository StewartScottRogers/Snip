using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Aggregates;

/// <summary>
/// Keeps the greatest (<c>max()</c>) or least (<c>min()</c>) non-NULL value in SQLite's order (<see cref="SqlValueComparer"/>),
/// or NULL when there is none. Of values that compare equal the first is kept: <c>max()</c> of <c>1</c> then <c>1.0</c>
/// is the INTEGER 1, of <c>1.0</c> then <c>1</c> the REAL 1.0 (observed, sqlite3 3.50.4).
/// </summary>
/// <param name="comparer">The order.</param>
/// <param name="direction">+1 to keep the greatest, -1 to keep the least.</param>
internal sealed class SqlExtremeValueAccumulator(SqlValueComparer comparer, int direction) : ISqlAggregateAccumulator
{
    private SqlValue? kept;

    /// <inheritdoc/>
    public void Step(IReadOnlyList<SqlValue> arguments)
    {
        SqlValue candidate = arguments[0];
        if (!candidate.IsNull && (kept is null || direction * comparer.Compare(candidate, kept) > 0))
        {
            kept = candidate;
        }
    }

    /// <inheritdoc/>
    public SqlValue Finish() => kept ?? SqlValue.Null;
}
