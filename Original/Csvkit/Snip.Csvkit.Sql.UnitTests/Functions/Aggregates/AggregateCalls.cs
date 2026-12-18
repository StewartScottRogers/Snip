using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;
using Snip.Csvkit.Sql.UnitTests.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Functions.Aggregates;

/// <summary>
/// Runs a built-in aggregate found through <see cref="SqlFunctionRegistry.BuiltIn"/> over one group's rows, in order.
/// Rows are separated by <c>" | "</c>, a row's arguments by <c>"; "</c>, each an SQL literal
/// (<see cref="StoredValues.Literal"/>); <c>*</c> is a row with no arguments, as <c>count(*)</c> steps. The result is
/// written as the sqlite3 shell shows <c>typeof(x) || ':' || x</c>.
/// </summary>
internal static class AggregateCalls
{
    internal static string Aggregate(string name, int argumentCount, string rows) =>
        StoredValues.Describe(Run(Find(name, argumentCount).Start(), rows));

    internal static IAggregateFunction Find(string name, int argumentCount)
    {
        Assert.IsTrue(
            SqlFunctionRegistry.BuiltIn.TryFindAggregate(name, argumentCount, out IAggregateFunction? function),
            $"{name}() taking {argumentCount} arguments is registered.");
        return function;
    }

    internal static SqlValue Run(ISqlAggregateAccumulator accumulator, string rows)
    {
        foreach (string row in rows.Length == 0 ? [] : rows.Split(" | "))
        {
            accumulator.Step(row == "*" ? [] : [.. row.Split("; ").Select(StoredValues.Literal)]);
        }

        return accumulator.Finish();
    }
}
