using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Functions.Registry;

/// <summary>A scalar function that returns its argument count, so a test can tell which one a lookup found.</summary>
internal sealed class FakeScalarFunction(string name, int argumentCount) : IScalarFunction
{
    public string Name => name;

    public int ArgumentCount => argumentCount;

    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments) => SqlValue.FromInteger(arguments.Count);
}

/// <summary>An aggregate function that counts the rows stepped.</summary>
internal sealed class FakeAggregateFunction(string name, int argumentCount) : IAggregateFunction
{
    public string Name => name;

    public int ArgumentCount => argumentCount;

    public ISqlAggregateAccumulator Start() => new RowCounter();

    private sealed class RowCounter : ISqlAggregateAccumulator
    {
        private long rows;

        public void Step(IReadOnlyList<SqlValue> arguments) => rows++;

        public SqlValue Finish() => SqlValue.FromInteger(rows);
    }
}
