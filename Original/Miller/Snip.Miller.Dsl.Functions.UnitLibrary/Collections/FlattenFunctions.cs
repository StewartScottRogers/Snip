namespace Snip.Miller.Dsl.Functions.CollectionsFunctions;

/// <summary>Miller's <c>flatten</c> and <c>unflatten</c>.</summary>
internal static class FlattenFunctions
{
    /// <summary>
    /// <c>flatten</c>: <c>flatten(prefix, separator, value)</c> or <c>flatten(value, separator)</c> turns a map or
    /// array into one flat map whose names join the keys with the separator, an empty map or array becoming
    /// <c>"{}"</c> or <c>"[]"</c>. A non-collection comes back as is; a prefix that is not a string or empty, or
    /// a separator that is not a non-empty string, gives error.
    /// </summary>
    /// <param name="call">The call.</param>
    /// <returns>The flat map, the value itself, or error.</returns>
    public static MillerValue Flatten(MillerFunctionCall call)
    {
        IReadOnlyList<MillerValue> arguments = call.Arguments;
        return arguments.Count == 2
            ? FlattenWith(MillerValue.Empty, arguments[1], arguments[0])
            : FlattenWith(arguments[0], arguments[1], arguments[2]);
    }

    /// <summary>
    /// <c>unflatten</c>: a copy of the map in which every field whose name holds the separator (with no empty
    /// piece) is put at the nested place its pieces name, maps keyed "1", "2", ... becoming arrays, and the string
    /// values <c>"{}"</c> and <c>"[]"</c> becoming an empty map and array. A non-map comes back as is; a separator
    /// that is not a non-empty string gives error.
    /// </summary>
    /// <param name="call">The call.</param>
    /// <returns>The nested map, the value itself, or error.</returns>
    public static MillerValue Unflatten(MillerFunctionCall call)
    {
        MillerValue input = call.Arguments[0];
        MillerValue separator = call.Arguments[1];
        if (separator.Kind != MillerValueKind.String)
        {
            return MillerValue.Error;
        }

        return input.Kind == MillerValueKind.Map ? MillerValue.FromMap(UnflattenMap(input.MapValue, separator.OutputText)) : input;
    }

    private static MillerValue FlattenWith(MillerValue prefix, MillerValue separator, MillerValue collection)
    {
        if (!CollectionValues.IsCollection(collection))
        {
            return collection;
        }

        if (!ArgumentsAreText(prefix, separator))
        {
            return MillerValue.Error;
        }

        MillerMap flat = new();
        if (prefix.Kind == MillerValueKind.String || CollectionValues.Children(collection).Any())
        {
            FlattenInto(flat, prefix.OutputText, separator.OutputText, collection);
        }

        return MillerValue.FromMap(flat);
    }

    private static bool ArgumentsAreText(MillerValue prefix, MillerValue separator) =>
        separator.Kind == MillerValueKind.String && (prefix.Kind == MillerValueKind.String || prefix.Kind == MillerValueKind.Empty);

    private static void FlattenInto(MillerMap flat, string name, string separator, MillerValue value)
    {
        if (!CollectionValues.IsCollection(value))
        {
            flat.Put(name, value.DeepCopy());
            return;
        }

        if (!CollectionValues.Children(value).Any())
        {
            flat.Put(name, MillerValue.FromString(value.Kind == MillerValueKind.Map ? "{}" : "[]"));
            return;
        }

        foreach (KeyValuePair<string, MillerValue> entry in CollectionValues.Entries(value))
        {
            FlattenInto(flat, name.Length == 0 ? entry.Key : name + separator + entry.Key, separator, entry.Value);
        }
    }

    private static MillerMap UnflattenMap(MillerMap input, string separator)
    {
        MillerMap nested = new();
        HashSet<string> nestedNames = new(StringComparer.Ordinal);
        foreach (KeyValuePair<string, MillerValue> field in input)
        {
            MillerValue value = UnflattenTerminal(field.Value.DeepCopy());
            string[] pieces = field.Key.Split(separator);
            if (pieces.Length == 1 || pieces.Contains(string.Empty))
            {
                nested.Put(field.Key, value);
                continue;
            }

            nestedNames.Add(pieces[0]);
            PutNested(nested, pieces, value);
        }

        foreach (string name in nestedNames)
        {
            nested.Put(name, ArrayFunctions.ArrayifyInPlace(nested.Get(name)));
        }

        return nested;
    }

    private static void PutNested(MillerMap map, string[] pieces, MillerValue value)
    {
        foreach (string piece in pieces[..^1])
        {
            MillerValue next = map.Get(piece);
            if (next.Kind == MillerValueKind.Array)
            {
                return;
            }

            if (next.Kind != MillerValueKind.Map)
            {
                next = MillerValue.FromMap(new MillerMap());
                map.Put(piece, next);
            }

            map = next.MapValue;
        }

        map.Put(pieces[^1], value);
    }

    private static MillerValue UnflattenTerminal(MillerValue value)
    {
        if (value.Kind != MillerValueKind.String)
        {
            return value;
        }

        return value.OutputText switch
        {
            "{}" => MillerValue.FromMap(new MillerMap()),
            "[]" => MillerValue.FromArray([]),
            _ => value,
        };
    }
}
