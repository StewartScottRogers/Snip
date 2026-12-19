using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Aggregates;

/// <summary>Steps a <see cref="SqlSummation"/> with each row's argument and finishes with one of its results.</summary>
/// <param name="result">Reads the aggregate's value from the finished summation.</param>
internal sealed class SummationAccumulator(Func<SqlSummation, SqlValue> result) : ISqlAggregateAccumulator
{
    private readonly SqlSummation summation = new();

    /// <inheritdoc/>
    public void Step(IReadOnlyList<SqlValue> arguments) => summation.Add(arguments[0]);

    /// <inheritdoc/>
    public SqlValue Finish() => result(summation);
}
