using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Aggregates;

/// <summary>
/// An aggregate called with <c>DISTINCT</c> (<c>lang_aggfunc.html</c>): duplicate arguments are filtered before they
/// reach the aggregate. DISTINCT takes exactly one argument (the parser refuses more: <c>DISTINCT aggregates must have
/// exactly one argument</c>). Observed, sqlite3 3.50.4: values are duplicates when they compare equal under the
/// argument's collation, so <c>1</c> and <c>1.0</c> are one value but <c>'1'</c> and <c>x'31'</c> are others, and the
/// first of equal values is the one passed on (<c>sum(DISTINCT x)</c> over <c>1.0</c>, <c>1</c> is the REAL 1.0).
/// </summary>
public sealed class SqlDistinctAccumulator : ISqlAggregateAccumulator
{
    private readonly ISqlAggregateAccumulator aggregate;
    private readonly SortedSet<SqlValue> seen;

    /// <summary>Wraps an aggregate's accumulator so it sees each distinct argument once.</summary>
    /// <param name="aggregate">The accumulator of the aggregate called with DISTINCT.</param>
    /// <param name="collation">The argument expression's collation.</param>
    public SqlDistinctAccumulator(ISqlAggregateAccumulator aggregate, SqlCollation collation)
    {
        ArgumentNullException.ThrowIfNull(aggregate);
        this.aggregate = aggregate;
        seen = new SortedSet<SqlValue>(new SqlValueComparer(collation));
    }

    /// <inheritdoc/>
    public void Step(IReadOnlyList<SqlValue> arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        if (seen.Add(arguments[0]))
        {
            aggregate.Step(arguments);
        }
    }

    /// <inheritdoc/>
    public SqlValue Finish() => aggregate.Finish();
}
