using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Registry;

/// <summary>The running state of one aggregate function over one group's rows.</summary>
public interface ISqlAggregateAccumulator
{
    /// <summary>Takes one row's evaluated arguments.</summary>
    /// <param name="arguments">The arguments.</param>
    void Step(IReadOnlyList<SqlValue> arguments);

    /// <summary>The aggregate's value over every row stepped so far.</summary>
    /// <returns>The result.</returns>
    SqlValue Finish();
}
