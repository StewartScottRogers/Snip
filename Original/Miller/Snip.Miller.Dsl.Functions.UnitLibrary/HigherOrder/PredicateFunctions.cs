namespace Snip.Miller.Dsl.Functions.HigherOrderFunctions;

/// <summary>
/// Miller's higher-order functions that call a predicate function literal: <c>select</c>, <c>any</c> and
/// <c>every</c>. The literal takes an element, or a map entry's key and value, and must return a boolean.
/// A non-collection first argument gives <c>(error)</c>.
/// </summary>
internal static class PredicateFunctions
{
    /// <summary><c>select</c>: a copy of the elements or entries the predicate is true of, in order.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The selected array or map.</returns>
    public static MillerValue Select(MillerFunctionCall call)
    {
        MillerValue input = call.Arguments[0];
        return input.Kind switch
        {
            MillerValueKind.Array => SelectFromArray(input.ArrayValue, HigherOrderArguments.RequireCallback(call)),
            MillerValueKind.Map => SelectFromMap(input.MapValue, HigherOrderArguments.RequireCallback(call)),
            _ => MillerValue.Error,
        };
    }

    /// <summary><c>any</c>: whether the predicate is true of some element or entry, stopping at the first.</summary>
    /// <param name="call">The call.</param>
    /// <returns>A boolean.</returns>
    public static MillerValue Any(MillerFunctionCall call) => FindFirst(call, "any", sought: true);

    /// <summary><c>every</c>: whether the predicate is true of every element or entry, stopping at the first false.</summary>
    /// <param name="call">The call.</param>
    /// <returns>A boolean.</returns>
    public static MillerValue Every(MillerFunctionCall call) => FindFirst(call, "every", sought: false);

    private static MillerValue FindFirst(MillerFunctionCall call, string functionName, bool sought)
    {
        IEnumerable<MillerValue[]>? argumentLists = ArgumentLists(call.Arguments[0]);
        if (argumentLists is null)
        {
            return MillerValue.Error;
        }

        MillerFunctionCallback predicate = HigherOrderArguments.RequireCallback(call);
        bool found = argumentLists.Any(arguments => HigherOrderArguments.RequireBoolean(predicate(arguments), functionName) == sought);
        return MillerValue.FromBoolean(found == sought);
    }

    private static IEnumerable<MillerValue[]>? ArgumentLists(MillerValue input) => input.Kind switch
    {
        MillerValueKind.Array => input.ArrayValue.Select(element => new[] { element }),
        MillerValueKind.Map => input.MapValue.Select(entry => HigherOrderArguments.EntryArguments(entry.Key, entry.Value)),
        _ => null,
    };

    private static MillerValue SelectFromArray(IReadOnlyList<MillerValue> elements, MillerFunctionCallback predicate)
    {
        List<MillerValue> selected = [];
        foreach (MillerValue element in elements)
        {
            if (HigherOrderArguments.RequireBoolean(predicate([element]), "select"))
            {
                selected.Add(element.DeepCopy());
            }
        }

        return MillerValue.FromArray(selected);
    }

    private static MillerValue SelectFromMap(MillerMap map, MillerFunctionCallback predicate)
    {
        MillerMap selected = new();
        foreach (KeyValuePair<string, MillerValue> entry in map)
        {
            if (HigherOrderArguments.RequireBoolean(predicate(HigherOrderArguments.EntryArguments(entry.Key, entry.Value)), "select"))
            {
                selected.Put(entry.Key, entry.Value.DeepCopy());
            }
        }

        return MillerValue.FromMap(selected);
    }
}
