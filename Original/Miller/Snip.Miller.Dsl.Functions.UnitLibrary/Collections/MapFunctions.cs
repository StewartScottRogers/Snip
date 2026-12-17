namespace Snip.Miller.Dsl.Functions.CollectionsFunctions;

/// <summary>Miller's <c>mapselect</c>, <c>mapexcept</c>, <c>mapsum</c> and <c>mapdiff</c>.</summary>
internal static class MapFunctions
{
    /// <summary><c>mapselect</c>: a copy of the map's fields whose names the other arguments give (strings, ints or arrays of them), in the map's order.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The map, or error.</returns>
    public static MillerValue MapSelect(MillerFunctionCall call)
    {
        HashSet<string>? names = CollectNames(call.Arguments);
        if (names is null)
        {
            return MillerValue.Error;
        }

        MillerMap selected = new();
        foreach (KeyValuePair<string, MillerValue> field in call.Arguments[0].MapValue.Where(field => names.Contains(field.Key)))
        {
            selected.Put(field.Key, field.Value.DeepCopy());
        }

        return MillerValue.FromMap(selected);
    }

    /// <summary><c>mapexcept</c>: a copy of the map without the fields the other arguments name (strings, ints or arrays of them).</summary>
    /// <param name="call">The call.</param>
    /// <returns>The map, or error.</returns>
    public static MillerValue MapExcept(MillerFunctionCall call)
    {
        HashSet<string>? names = CollectNames(call.Arguments);
        if (names is null)
        {
            return MillerValue.Error;
        }

        MillerMap kept = call.Arguments[0].MapValue.Copy();
        foreach (string name in names)
        {
            kept.Remove(name);
        }

        return MillerValue.FromMap(kept);
    }

    /// <summary><c>mapsum</c>: the maps merged left to right, later values winning; no argument gives an empty map, one gives it back as is.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The map, or error.</returns>
    public static MillerValue MapSum(MillerFunctionCall call) =>
        Combine(call.Arguments, (result, other) =>
        {
            foreach (KeyValuePair<string, MillerValue> field in other)
            {
                result.Put(field.Key, field.Value.DeepCopy());
            }
        });

    /// <summary><c>mapdiff</c>: the first map without any field another map has; no argument gives an empty map, one gives it back as is.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The map, or error.</returns>
    public static MillerValue MapDiff(MillerFunctionCall call) =>
        Combine(call.Arguments, (result, other) =>
        {
            foreach (string name in other.Names)
            {
                result.Remove(name);
            }
        });

    private static HashSet<string>? CollectNames(IReadOnlyList<MillerValue> arguments)
    {
        if (arguments[0].Kind != MillerValueKind.Map)
        {
            return null;
        }

        HashSet<string> names = new(StringComparer.Ordinal);
        foreach (MillerValue argument in arguments.Skip(1))
        {
            IEnumerable<MillerValue> keys = argument.Kind == MillerValueKind.Array ? argument.ArrayValue : [argument];
            foreach (MillerValue key in keys)
            {
                if (!CollectionValues.IsKey(key))
                {
                    return null;
                }

                names.Add(key.OutputText);
            }
        }

        return names;
    }

    private static MillerValue Combine(IReadOnlyList<MillerValue> maps, Action<MillerMap, MillerMap> combine)
    {
        if (maps.Count == 0)
        {
            return MillerValue.FromMap(new MillerMap());
        }

        if (maps.Count == 1)
        {
            return maps[0];
        }

        if (maps.Any(map => map.Kind != MillerValueKind.Map))
        {
            return MillerValue.Error;
        }

        MillerMap result = maps[0].MapValue.Copy();
        foreach (MillerValue other in maps.Skip(1))
        {
            combine(result, other.MapValue);
        }

        return MillerValue.FromMap(result);
    }
}
