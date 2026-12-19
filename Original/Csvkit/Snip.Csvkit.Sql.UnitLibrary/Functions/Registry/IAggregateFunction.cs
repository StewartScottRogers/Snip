namespace Snip.Csvkit.Sql.Functions.Registry;

/// <summary>
/// An aggregate SQL function such as <c>count(x)</c> or <c>group_concat(x, y)</c>: one result from the rows of a group.
/// Each function is its own file and adds itself to <see cref="SqlFunctionRegistry.BuiltIn"/> (see that type).
/// </summary>
public interface IAggregateFunction
{
    /// <summary>The function's name, matched without regard to ASCII case.</summary>
    string Name { get; }

    /// <summary>The number of arguments it takes, or <see cref="SqlFunctionRegistry.AnyArgumentCount"/> for any number.</summary>
    int ArgumentCount { get; }

    /// <summary>Starts a new group.</summary>
    /// <returns>An empty accumulator for one group's rows.</returns>
    ISqlAggregateAccumulator Start();
}
