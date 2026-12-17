namespace Snip.Miller.Dsl.Functions.HigherOrderFunctions;

/// <summary>
/// Miller's <c>reduce</c> and <c>fold</c>: carry an accumulator across an array's elements, or across a
/// map's entries as a single-entry map, through a function literal. A non-collection first argument
/// gives <c>(error)</c>. As in Miller 6.24.0, an array's absent result is reported under <c>apply</c>
/// and a map's bad result or <c>fold</c> accumulator under <c>reduce</c>.
/// </summary>
internal static class AccumulatingFunctions
{
    /// <summary>
    /// <c>reduce(collection, function)</c>: starts from the first element or entry; an empty collection
    /// gives itself back.
    /// </summary>
    /// <param name="call">The call.</param>
    /// <returns>The final accumulator.</returns>
    public static MillerValue Reduce(MillerFunctionCall call)
    {
        MillerValue input = call.Arguments[0];
        return input.Kind switch
        {
            MillerValueKind.Array => ReduceArray(input, HigherOrderArguments.RequireCallback(call)),
            MillerValueKind.Map => ReduceMap(input, HigherOrderArguments.RequireCallback(call)),
            _ => MillerValue.Error,
        };
    }

    /// <summary>
    /// <c>fold(collection, function, initial)</c>: starts from <c>initial</c>, which for a map must be a
    /// single-entry map; an empty map gives absent.
    /// </summary>
    /// <param name="call">The call.</param>
    /// <returns>The final accumulator.</returns>
    public static MillerValue Fold(MillerFunctionCall call)
    {
        MillerValue input = call.Arguments[0];
        return input.Kind switch
        {
            MillerValueKind.Array => FoldElements(input.ArrayValue, 0, call.Arguments[2].DeepCopy(), HigherOrderArguments.RequireCallback(call)),
            MillerValueKind.Map => FoldMap(input.MapValue, call.Arguments[2], HigherOrderArguments.RequireCallback(call)),
            _ => MillerValue.Error,
        };
    }

    private static MillerValue ReduceArray(MillerValue input, MillerFunctionCallback function)
    {
        IReadOnlyList<MillerValue> elements = input.ArrayValue;
        return elements.Count == 0 ? input : FoldElements(elements, 1, elements[0].DeepCopy(), function);
    }

    private static MillerValue FoldElements(IReadOnlyList<MillerValue> elements, int start, MillerValue accumulator, MillerFunctionCallback function)
    {
        for (int index = start; index < elements.Count; index++)
        {
            accumulator = HigherOrderArguments.RequireValue(function([accumulator, elements[index]]), "apply");
        }

        return accumulator;
    }

    private static MillerValue ReduceMap(MillerValue input, MillerFunctionCallback function)
    {
        MillerMap map = input.MapValue;
        if (map.Count == 0)
        {
            return input;
        }

        MillerMap first = new();
        first.Put(map.Names[0], map.Get(map.Names[0]));
        return FoldEntries(map.Skip(1), first, function);
    }

    private static MillerValue FoldMap(MillerMap map, MillerValue initial, MillerFunctionCallback function) =>
        map.Count == 0
            ? MillerValue.Absent
            : FoldEntries(map, HigherOrderArguments.RequireAccumulatorPair(initial).Copy(), function);

    private static MillerValue FoldEntries(IEnumerable<KeyValuePair<string, MillerValue>> entries, MillerMap accumulator, MillerFunctionCallback function)
    {
        foreach (KeyValuePair<string, MillerValue> entry in entries)
        {
            string accumulatorKey = accumulator.Names[0];
            MillerValue returned = function(
                [MillerValue.FromString(accumulatorKey), accumulator.Get(accumulatorKey), MillerValue.FromString(entry.Key), entry.Value.DeepCopy()]);
            accumulator = HigherOrderArguments.RequireReturnedPair(returned, "reduce");
        }

        return MillerValue.FromMap(accumulator);
    }
}
