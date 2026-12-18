using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Aggregates;

/// <summary>
/// An aggregate whose result depends on how its argument's TEXT values compare, so it takes the argument's collation:
/// <c>min(x COLLATE NOCASE)</c> and <c>max(x COLLATE NOCASE)</c> (observed, sqlite3 3.50.4). <see cref="IAggregateFunction.Start"/>
/// uses BINARY.
/// </summary>
public interface ICollatingAggregateFunction : IAggregateFunction
{
    /// <summary>Starts a new group that compares TEXT values under <paramref name="collation"/>.</summary>
    /// <param name="collation">The argument expression's collation.</param>
    /// <returns>An empty accumulator for one group's rows.</returns>
    ISqlAggregateAccumulator Start(SqlCollation collation);
}
