namespace Snip.Miller.Dsl.Functions.CollectionsFunctions;

/// <summary>Miller's <c>haskey</c> and <c>hasvalue</c>.</summary>
internal static class MembershipFunctions
{
    /// <summary>
    /// <c>haskey</c>: for an array, whether an int is an in-bounds 1-up or negative index (a string gives false);
    /// for a map, whether a string or int names a field. Any other key, or a non-collection, gives error.
    /// </summary>
    /// <param name="call">The call.</param>
    /// <returns>True, false or error.</returns>
    public static MillerValue HasKey(MillerFunctionCall call)
    {
        MillerValue collection = call.Arguments[0];
        MillerValue key = call.Arguments[1];
        return collection.Kind switch
        {
            MillerValueKind.Array => HasIndex(collection.ArrayValue.Count, key),
            MillerValueKind.Map => CollectionValues.IsKey(key) ? MillerValue.FromBoolean(collection.MapValue.Contains(key.OutputText)) : MillerValue.Error,
            _ => MillerValue.Error,
        };
    }

    /// <summary><c>hasvalue</c>: whether any element or field value equals the second argument, as Miller compares; error for a non-collection.</summary>
    /// <param name="call">The call.</param>
    /// <returns>True, false or error.</returns>
    public static MillerValue HasValue(MillerFunctionCall call)
    {
        MillerValue collection = call.Arguments[0];
        MillerValue wanted = call.Arguments[1];
        return CollectionValues.IsCollection(collection)
            ? MillerValue.FromBoolean(CollectionValues.Children(collection).Any(child => CollectionValues.AreEqual(child, wanted)))
            : MillerValue.Error;
    }

    private static MillerValue HasIndex(int count, MillerValue key)
    {
        if (key.Kind == MillerValueKind.String)
        {
            return MillerValue.False;
        }

        if (key.Kind != MillerValueKind.Int)
        {
            return MillerValue.Error;
        }

        long index = key.IntValue;
        return MillerValue.FromBoolean((index >= 1 && index <= count) || (index <= -1 && index >= -count));
    }
}
