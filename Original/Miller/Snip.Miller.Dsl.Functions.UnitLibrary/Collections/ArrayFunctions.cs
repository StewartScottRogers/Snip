namespace Snip.Miller.Dsl.Functions.CollectionsFunctions;

/// <summary>Miller's <c>append</c>, <c>concat</c>, <c>get_keys</c>, <c>get_values</c> and <c>arrayify</c>.</summary>
internal static class ArrayFunctions
{
    /// <summary><c>append</c>: a copy of the array with a copy of the second argument at the end; error when the first is not an array.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The array, or error.</returns>
    public static MillerValue Append(MillerFunctionCall call)
    {
        MillerValue array = call.Arguments[0];
        return array.Kind == MillerValueKind.Array
            ? MillerValue.FromArray([.. array.ArrayValue.Select(element => element.DeepCopy()), call.Arguments[1].DeepCopy()])
            : MillerValue.Error;
    }

    /// <summary><c>concat</c>: one array of every argument, an array argument giving its elements and any other value itself.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The array.</returns>
    public static MillerValue Concat(MillerFunctionCall call) =>
        MillerValue.FromArray([.. call.Arguments
            .SelectMany(argument => argument.Kind == MillerValueKind.Array ? argument.ArrayValue : [argument])
            .Select(element => element.DeepCopy())]);

    /// <summary><c>get_keys</c>: a map's field names as strings, or an array's 1-up indices; error for anything else.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The array of keys, or error.</returns>
    public static MillerValue GetKeys(MillerFunctionCall call)
    {
        MillerValue collection = call.Arguments[0];
        return collection.Kind switch
        {
            MillerValueKind.Map => MillerValue.FromArray([.. collection.MapValue.Names.Select(MillerValue.FromString)]),
            MillerValueKind.Array => MillerValue.FromArray([.. Enumerable.Range(1, collection.ArrayValue.Count).Select(index => MillerValue.FromInt(index))]),
            _ => MillerValue.Error,
        };
    }

    /// <summary><c>get_values</c>: copies of a map's field values or an array's elements; error for anything else.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The array of values, or error.</returns>
    public static MillerValue GetValues(MillerFunctionCall call)
    {
        MillerValue collection = call.Arguments[0];
        return CollectionValues.IsCollection(collection)
            ? MillerValue.FromArray([.. CollectionValues.Children(collection).Select(child => child.DeepCopy())])
            : MillerValue.Error;
    }

    /// <summary><c>arrayify</c>: a copy in which every non-empty map keyed "1", "2", ... in order becomes an array, all the way down.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The converted value; a non-collection comes back as is.</returns>
    public static MillerValue Arrayify(MillerFunctionCall call) => MapArrayifier.Arrayify(call.Arguments[0].DeepCopy());
}
