namespace Snip.Miller.Dsl.Functions.HigherOrderFunctions;

/// <summary>
/// Miller's <c>apply</c>: maps each array element through a function literal, which must return a value,
/// or each map entry through one taking the key and value, which must return a single-entry map. A
/// non-collection first argument gives <c>(error)</c>.
/// </summary>
internal static class ApplyFunction
{
    /// <summary><c>apply(collection, function)</c>.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The mapped array or map.</returns>
    public static MillerValue Apply(MillerFunctionCall call)
    {
        MillerValue input = call.Arguments[0];
        return input.Kind switch
        {
            MillerValueKind.Array => ApplyToArray(input.ArrayValue, HigherOrderArguments.RequireCallback(call)),
            MillerValueKind.Map => ApplyToMap(input.MapValue, HigherOrderArguments.RequireCallback(call)),
            _ => MillerValue.Error,
        };
    }

    private static MillerValue ApplyToArray(IReadOnlyList<MillerValue> elements, MillerFunctionCallback function)
    {
        MillerValue[] mapped = new MillerValue[elements.Count];
        for (int index = 0; index < elements.Count; index++)
        {
            mapped[index] = HigherOrderArguments.RequireValue(function([elements[index]]), "apply");
        }

        return MillerValue.FromArray(mapped);
    }

    private static MillerValue ApplyToMap(MillerMap map, MillerFunctionCallback function)
    {
        MillerMap mapped = new();
        foreach (KeyValuePair<string, MillerValue> entry in map)
        {
            MillerMap pair = HigherOrderArguments.RequireReturnedPair(function(HigherOrderArguments.EntryArguments(entry.Key, entry.Value)), "apply");
            string key = pair.Names[0];
            mapped.Put(key, pair.Get(key));
        }

        return MillerValue.FromMap(mapped);
    }
}
