namespace Snip.Miller.Dsl.Evaluator.Runtime;

/// <summary>
/// Reads, writes and removes values inside maps and arrays by a list of indices, as mlr 6.24.0's
/// <c>Mlrval.PutIndexed</c>, <c>RemoveIndexed</c>, <c>MapGet</c> and <c>ArrayGet</c> do
/// (<c>pkg/mlrval/mlrval_collections.go</c>). Maps change in place; an array is replaced by a
/// changed copy, which the caller stores back, since an array value never changes.
/// </summary>
internal static class DslIndexing
{
    /// <summary>Writes <paramref name="rvalue"/> at <paramref name="indices"/> inside <paramref name="baseValue"/>.</summary>
    /// <param name="baseValue">The value written into: a map, an array, or anything else, which becomes one.</param>
    /// <param name="indices">The indices, at least one.</param>
    /// <param name="rvalue">The value to write; it is copied.</param>
    /// <returns>The base value after the write, to store back in place of <paramref name="baseValue"/>.</returns>
    public static MillerValue PutIndexed(MillerValue baseValue, IReadOnlyList<MillerValue> indices, MillerValue rvalue)
    {
        if (baseValue.Kind == MillerValueKind.Map)
        {
            PutIndexedOnMap(baseValue.MapValue, indices, rvalue);
            return baseValue;
        }

        if (baseValue.Kind == MillerValueKind.Array)
        {
            return PutIndexedOnArray(baseValue.ArrayValue, indices, rvalue);
        }

        return PutIndexedOnScalar(baseValue, indices, rvalue);
    }

    /// <summary>Writes <paramref name="rvalue"/> at <paramref name="indices"/> inside <paramref name="map"/>, which changes in place.</summary>
    /// <param name="map">The map.</param>
    /// <param name="indices">The indices; none replaces the whole map with the map <paramref name="rvalue"/> holds.</param>
    /// <param name="rvalue">The value to write; it is copied.</param>
    public static void PutIndexedOnMap(MillerMap map, IReadOnlyList<MillerValue> indices, MillerValue rvalue)
    {
        if (indices.Count == 0)
        {
            ReplaceMap(map, rvalue);
            return;
        }

        MillerValue baseIndex = indices[0];
        if (indices.Count == 1)
        {
            PutCopyWithIndex(map, baseIndex, rvalue);
            return;
        }

        if (!IsStringOrInt(baseIndex))
        {
            throw new DslRuntimeException("map indices must be string, int, or array thereof; got " + baseIndex.TypeName);
        }

        string key = baseIndex.OutputText;
        MillerValue existing = map.Get(key);
        MillerValue next = existing.Kind == MillerValueKind.Absent ? NewValueForAutoDeepen(indices[1]) : existing;
        map.Put(key, PutIndexedOneLevelDown(next, indices, rvalue));
    }

    /// <summary>Writes a copy of <paramref name="value"/> under <paramref name="key"/>, as Go's <c>PutCopyWithMlrvalIndex</c>.</summary>
    /// <param name="map">The map.</param>
    /// <param name="key">The key: a string, empty or an int.</param>
    /// <param name="value">The value.</param>
    public static void PutCopyWithIndex(MillerMap map, MillerValue key, MillerValue value)
    {
        if (key.Kind is not (MillerValueKind.String or MillerValueKind.Empty or MillerValueKind.Int))
        {
            throw new DslRuntimeException("record/map indices must be string, int, or array thereof; got " + key.TypeName);
        }

        map.Put(key.OutputText, value.DeepCopy());
    }

    /// <summary>Removes what <paramref name="indices"/> name inside <paramref name="baseValue"/>; a bad index removes nothing, as Miller ignores the error.</summary>
    /// <param name="baseValue">The value removed from.</param>
    /// <param name="indices">The indices, at least one.</param>
    /// <returns>The base value after the removal, to store back in place of <paramref name="baseValue"/>.</returns>
    public static MillerValue RemoveIndexed(MillerValue baseValue, IReadOnlyList<MillerValue> indices)
    {
        if (baseValue.Kind == MillerValueKind.Map)
        {
            RemoveIndexedOnMap(baseValue.MapValue, indices);
            return baseValue;
        }

        return baseValue.Kind == MillerValueKind.Array ? RemoveIndexedOnArray(baseValue, indices) : baseValue;
    }

    /// <summary>Removes what <paramref name="indices"/> name inside <paramref name="map"/>, which changes in place.</summary>
    /// <param name="map">The map.</param>
    /// <param name="indices">The indices, at least one.</param>
    public static void RemoveIndexedOnMap(MillerMap map, IReadOnlyList<MillerValue> indices)
    {
        MillerValue baseIndex = indices[0];
        if (!IsStringOrInt(baseIndex))
        {
            return;
        }

        string key = baseIndex.OutputText;
        if (indices.Count == 1)
        {
            map.Remove(key);
            return;
        }

        MillerValue existing = map.Get(key);
        if (existing.Kind != MillerValueKind.Absent)
        {
            map.Put(key, RemoveIndexedOneLevelDown(existing, indices));
        }
    }

    /// <summary>Reads an array by a 1-up index, negative from the end, as Go's <c>ArrayGet</c>.</summary>
    /// <param name="array">The array's elements.</param>
    /// <param name="index">The index.</param>
    /// <returns>The element, absent out of bounds (index 0 included), or error for an index that is not an int.</returns>
    public static MillerValue ArrayGet(IReadOnlyList<MillerValue> array, MillerValue index)
    {
        if (index.Kind != MillerValueKind.Int)
        {
            return MillerError.NeededType("array [] index", index, "int");
        }

        int? position = UnaliasIndex(array.Count, index.IntValue);
        return position is null ? MillerValue.Absent : array[position.Value];
    }

    /// <summary>Turns Miller's 1-up index (negative from the end) into a 0-up position, as Go's <c>UnaliasArrayLengthIndex</c>.</summary>
    /// <param name="length">The array's length.</param>
    /// <param name="index">The 1-up index.</param>
    /// <returns>The 0-up position, or <see langword="null"/> when it is out of bounds.</returns>
    public static int? UnaliasIndex(int length, long index)
    {
        if (index >= 1)
        {
            return index <= length ? (int)(index - 1) : null;
        }

        return index <= -1 && -length <= index ? (int)(index + length) : null;
    }

    private static bool IsStringOrInt(MillerValue value) => value.Kind is MillerValueKind.String or MillerValueKind.Int;

    private static IReadOnlyList<MillerValue> Rest(IReadOnlyList<MillerValue> indices) => [.. indices.Skip(1)];

    private static MillerValue PutIndexedOneLevelDown(MillerValue inner, IReadOnlyList<MillerValue> indices, MillerValue rvalue) =>
        DslCallStack.Run((Inner: inner, Indices: Rest(indices), Rvalue: rvalue), static step => PutIndexed(step.Inner, step.Indices, step.Rvalue));

    private static MillerValue RemoveIndexedOneLevelDown(MillerValue inner, IReadOnlyList<MillerValue> indices) =>
        DslCallStack.Run((Inner: inner, Indices: Rest(indices)), static step => RemoveIndexed(step.Inner, step.Indices));

    private static void ReplaceMap(MillerMap map, MillerValue rvalue)
    {
        if (rvalue.Kind != MillerValueKind.Map)
        {
            throw new DslRuntimeException("Cannot assign non-map to existing map; got " + rvalue.TypeName + ".");
        }

        MillerMap copy = rvalue.MapValue.Copy();
        foreach (string name in map.Names.ToList())
        {
            map.Remove(name);
        }

        foreach (KeyValuePair<string, MillerValue> field in copy)
        {
            map.Put(field.Key, field.Value);
        }
    }

    private static MillerValue PutIndexedOnScalar(MillerValue baseValue, IReadOnlyList<MillerValue> indices, MillerValue rvalue)
    {
        MillerValue baseIndex = indices[0];
        if (baseIndex.Kind == MillerValueKind.String)
        {
            MillerValue map = MillerValue.FromMap(new MillerMap());
            PutIndexedOnMap(map.MapValue, indices, rvalue);
            return map;
        }

        if (baseIndex.Kind == MillerValueKind.Int)
        {
            return PutIndexedOnArray([], indices, rvalue);
        }

        throw new DslRuntimeException("only maps and arrays are indexable; got " + baseValue.TypeName);
    }

    private static MillerValue NewValueForAutoDeepen(MillerValue nextIndex)
    {
        if (!IsStringOrInt(nextIndex))
        {
            throw new DslRuntimeException("indices must be string, int, or array thereof; got " + nextIndex.TypeName);
        }

        return MillerValue.FromMap(new MillerMap());
    }

    private static MillerValue PutIndexedOnArray(IReadOnlyList<MillerValue> array, IReadOnlyList<MillerValue> indices, MillerValue rvalue)
    {
        MillerValue index = indices[0];
        if (index.Kind != MillerValueKind.Int)
        {
            throw new DslRuntimeException("Array index must be int, but was " + index.TypeName + ".");
        }

        List<MillerValue> elements = [.. array];
        int position = PositionForWrite(elements, index.IntValue);
        elements[position] = indices.Count == 1 ? rvalue.DeepCopy() : PutIndexedInElement(elements[position], indices, rvalue);
        return MillerValue.FromArray(elements);
    }

    private static MillerValue PutIndexedInElement(MillerValue element, IReadOnlyList<MillerValue> indices, MillerValue rvalue)
    {
        MillerValue nextIndex = indices[1];
        MillerValue container = nextIndex.Kind switch
        {
            MillerValueKind.String => element.Kind == MillerValueKind.Map ? element : MillerValue.FromMap(new MillerMap()),
            MillerValueKind.Int => element.Kind == MillerValueKind.Array ? element : MillerValue.FromArray([]),
            _ => throw new DslRuntimeException("indices must be string, int, or array thereof; got " + nextIndex.TypeName),
        };
        return PutIndexedOneLevelDown(container, indices, rvalue);
    }

    private static int PositionForWrite(List<MillerValue> elements, long index)
    {
        int? position = UnaliasIndex(elements.Count, index);
        if (position is not null)
        {
            return position.Value;
        }

        if (index == 0)
        {
            throw new DslRuntimeException("zero indices are not supported. Indices are 1-up");
        }

        if (index < 0)
        {
            throw new DslRuntimeException("cannot use negative indices to auto-lengthen arrays");
        }

        while (elements.Count < index)
        {
            elements.Add(MillerValue.Null);
        }

        return (int)(index - 1);
    }

    private static MillerValue RemoveIndexedOnArray(MillerValue baseValue, IReadOnlyList<MillerValue> indices)
    {
        IReadOnlyList<MillerValue> array = baseValue.ArrayValue;
        MillerValue index = indices[0];
        int? position = index.Kind == MillerValueKind.Int ? UnaliasIndex(array.Count, index.IntValue) : null;
        if (position is null)
        {
            return baseValue;
        }

        List<MillerValue> elements = [.. array];
        if (indices.Count == 1)
        {
            elements.RemoveAt(position.Value);
        }
        else
        {
            elements[position.Value] = RemoveIndexedOneLevelDown(elements[position.Value], indices);
        }

        return MillerValue.FromArray(elements);
    }
}
