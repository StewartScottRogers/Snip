namespace Snip.Miller.Dsl.Functions.CollectionsFunctions;

/// <summary>Miller's <c>length</c>, <c>depth</c> and <c>leafcount</c>.</summary>
internal static class SizeFunctions
{
    /// <summary><c>length</c>: 0 for absent or error, the element or field count of a collection, 1 for any other value.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The length.</returns>
    public static MillerValue Length(MillerFunctionCall call)
    {
        MillerValue value = call.Arguments[0];
        return MillerValue.FromInt(value.Kind switch
        {
            MillerValueKind.Absent or MillerValueKind.Error => 0,
            MillerValueKind.Array => value.ArrayValue.Count,
            MillerValueKind.Map => value.MapValue.Count,
            _ => 1,
        });
    }

    /// <summary>
    /// <c>depth</c>: 0 for a scalar, one more than the deepest child for a collection, absent for absent and
    /// error for error, bytes or a funct. mlr 6.24.0 stops with an internal coding error on a collection holding an
    /// error, an absent, bytes or a funct; snip gives error there (ADR-0102).
    /// </summary>
    /// <param name="call">The call.</param>
    /// <returns>The depth.</returns>
    public static MillerValue Depth(MillerFunctionCall call) => DepthOf(call.Arguments[0]);

    /// <summary><c>leafcount</c>: the number of non-collection values inside, 1 for a scalar, absent for absent and error for error, bytes or a funct.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The leaf count.</returns>
    public static MillerValue Leafcount(MillerFunctionCall call)
    {
        MillerValue value = call.Arguments[0];
        return value.Kind switch
        {
            MillerValueKind.Absent or MillerValueKind.Error => value,
            MillerValueKind.Bytes or MillerValueKind.Function => MillerValue.Error,
            MillerValueKind.Null => MillerValue.FromInt(0),
            _ => MillerValue.FromInt(CountLeaves(value)),
        };
    }

    private static MillerValue DepthOf(MillerValue value) => value.Kind switch
    {
        MillerValueKind.Absent or MillerValueKind.Error => value,
        MillerValueKind.Bytes or MillerValueKind.Function => MillerValue.Error,
        MillerValueKind.Map or MillerValueKind.Array => DepthOfCollection(value),
        _ => MillerValue.FromInt(0),
    };

    private static MillerValue DepthOfCollection(MillerValue collection)
    {
        int deepest = 0;
        foreach ((MillerValue nested, int level) in CollectionValues.CollectionsWithin(collection))
        {
            if (CollectionValues.Children(nested).Any(HasNoDepth))
            {
                return MillerValue.Error;
            }

            deepest = Math.Max(deepest, level);
        }

        return MillerValue.FromInt(deepest);
    }

    private static bool HasNoDepth(MillerValue value) =>
        value.Kind is MillerValueKind.Absent or MillerValueKind.Error or MillerValueKind.Bytes or MillerValueKind.Function;

    private static long CountLeaves(MillerValue value) => CollectionValues.IsCollection(value)
        ? CollectionValues.CollectionsWithin(value).Sum(nested => CollectionValues.Children(nested.Collection).LongCount(child => !CollectionValues.IsCollection(child)))
        : 1;
}
