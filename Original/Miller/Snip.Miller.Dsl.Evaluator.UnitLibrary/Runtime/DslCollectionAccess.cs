namespace Snip.Miller.Dsl.Evaluator.Runtime;

/// <summary>
/// Reads inside values as mlr 6.24.0's index and slice expressions do (<c>pkg/dsl/cst/collections.go</c>):
/// <c>x[i]</c> on maps, arrays and strings, the positional <c>x[[n]]</c> (name) and <c>x[[[n]]]</c>
/// (value), and the slice <c>x[lo:hi]</c>. A wrong index gives error, a missing one absent.
/// </summary>
internal static class DslCollectionAccess
{
    /// <summary>Evaluates <c>base[index]</c>.</summary>
    /// <param name="baseValue">The value indexed.</param>
    /// <param name="index">The index; an array holding one int (or one array holding one int) asks by position.</param>
    /// <returns>The value found, absent, or error.</returns>
    public static MillerValue Index(MillerValue baseValue, MillerValue index)
    {
        MillerValue? positional = TryPositional(baseValue, index);
        return positional ?? IndexByKind(baseValue, index);
    }

    private static MillerValue MapGet(MillerMap map, MillerValue index)
    {
        try
        {
            return GetWithIndex(map, index);
        }
        catch (DslRuntimeException exception)
        {
            return MillerError.Because(exception.Message);
        }
    }

    private static MillerValue IndexByKind(MillerValue baseValue, MillerValue index) => baseValue.Kind switch
    {
        MillerValueKind.Array => DslIndexing.ArrayGet(baseValue.ArrayValue, index),
        MillerValueKind.Map => MapGet(baseValue.MapValue, index),
        MillerValueKind.String or MillerValueKind.Empty => IndexString(baseValue, index),
        MillerValueKind.Absent => MillerValue.Absent,
        _ => MillerError.Because($"cannot index base value {baseValue} of type {baseValue.TypeName}, which is not array, map, or string"),
    };

    /// <summary>Gives the name (key, or 1-up index for an array) at a position, as <c>x[[n]]</c> does.</summary>
    /// <param name="baseValue">The map or array.</param>
    /// <param name="position">The 1-up position, negative from the end.</param>
    /// <returns>The name, or absent out of bounds.</returns>
    public static MillerValue PositionalName(MillerValue baseValue, long position)
    {
        if (baseValue.Kind == MillerValueKind.Array)
        {
            int? zeroUp = DslIndexing.UnaliasIndex(baseValue.ArrayValue.Count, position);
            return zeroUp is null ? MillerValue.Absent : MillerValue.FromInt(zeroUp.Value + 1);
        }

        string? name = NameAt(baseValue.MapValue, position);
        return name is null ? MillerValue.Absent : MillerValue.FromString(name);
    }

    /// <summary>Gives the value at a position, as <c>x[[[n]]]</c> does.</summary>
    /// <param name="baseValue">The map or array.</param>
    /// <param name="position">The 1-up position, negative from the end.</param>
    /// <returns>The value, or absent out of bounds.</returns>
    public static MillerValue PositionalValue(MillerValue baseValue, long position)
    {
        if (baseValue.Kind == MillerValueKind.Array)
        {
            return DslIndexing.ArrayGet(baseValue.ArrayValue, MillerValue.FromInt(position));
        }

        string? name = NameAt(baseValue.MapValue, position);
        return name is null ? MillerValue.Absent : baseValue.MapValue.Get(name);
    }

    /// <summary>Gives the key at a 1-up position of a map, negative from the end, as Go's <c>GetNameAtPositionalIndex</c>.</summary>
    /// <param name="map">The map.</param>
    /// <param name="position">The position.</param>
    /// <returns>The key, or <see langword="null"/> out of bounds.</returns>
    public static string? NameAt(MillerMap map, long position) =>
        DslIndexing.UnaliasIndex(map.Count, position) is int zeroUp ? map.Names[zeroUp] : null;

    /// <summary>Gives the error of a positional name or value whose position is not an int; mlr words <c>$[[[...]]]</c> and <c>x[[...]]</c> alike.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The error.</returns>
    public static MillerValue NotAnIntPosition(MillerValue position) => MillerError.NeededType("$[[...]]", position, "int");

    /// <summary>Evaluates the array slice <c>base[lo:hi]</c>, 1-up and inclusive, as Go's <c>MillerSliceAccess</c>.</summary>
    /// <param name="array">The array's elements.</param>
    /// <param name="lower">The lower index, or empty for 1.</param>
    /// <param name="upper">The upper index, or empty for the length.</param>
    /// <returns>The slice, absent, or error.</returns>
    public static MillerValue SliceArray(IReadOnlyList<MillerValue> array, MillerValue lower, MillerValue upper)
    {
        if (lower.Kind == MillerValueKind.Absent || upper.Kind == MillerValueKind.Absent)
        {
            return MillerValue.Absent;
        }

        if (SliceBound(lower, 1) is not long lowerIndex)
        {
            return MillerError.NeededType("array/map/slice lower index", lower, "int or empty");
        }

        return SliceBound(upper, array.Count) is long upperIndex
            ? Slice(array, lowerIndex, upperIndex)
            : MillerError.NeededType("array/map/slice upper index", upper, "int or empty");
    }

    private static MillerValue Slice(IReadOnlyList<MillerValue> array, long lowerIndex, long upperIndex)
    {
        int lowerPosition = Math.Max(UnaliasRaw(array.Count, lowerIndex), 0);
        int upperPosition = Math.Min(UnaliasRaw(array.Count, upperIndex), array.Count - 1);
        return lowerPosition > upperPosition
            ? MillerValue.FromArray([])
            : MillerValue.FromArray([.. array.Skip(lowerPosition).Take(upperPosition - lowerPosition + 1).Select(element => element.DeepCopy())]);
    }

    /// <summary>Reads the record by <c>$[name]</c>, as Go's <c>GetWithMlrvalIndex</c>: a string or int names a field, an array of them walks nested maps.</summary>
    /// <param name="map">The record.</param>
    /// <param name="index">The name, or an array of names.</param>
    /// <returns>The value, or absent.</returns>
    /// <exception cref="DslRuntimeException">A name is neither a string nor an int, or the walk meets a value that is not a map.</exception>
    public static MillerValue GetWithIndex(MillerMap map, MillerValue index)
    {
        if (index.Kind != MillerValueKind.Array)
        {
            return GetWithSingleIndex(map, index);
        }

        IReadOnlyList<MillerValue> keys = index.ArrayValue;
        MillerMap current = map;
        MillerValue found = MillerValue.Absent;
        for (int position = 0; position < keys.Count; position++)
        {
            found = GetWithSingleIndex(current, keys[position]);
            if (found.Kind == MillerValueKind.Absent)
            {
                return found;
            }

            if (position < keys.Count - 1)
            {
                current = found.Kind == MillerValueKind.Map ? found.MapValue : throw new DslRuntimeException("cannot multi-index non-map");
            }
        }

        return found.DeepCopy();
    }

    private static MillerValue GetWithSingleIndex(MillerMap map, MillerValue key) =>
        key.Kind is MillerValueKind.String or MillerValueKind.Int
            ? map.Get(key.OutputText)
            : throw new DslRuntimeException("record/map indices must be string, int, or array thereof; got " + key.TypeName);

    private static MillerValue? TryPositional(MillerValue baseValue, MillerValue index)
    {
        MillerValue? inner = SingleElement(index);
        if (inner is null)
        {
            return null;
        }

        bool byValue = inner.Kind == MillerValueKind.Array;
        MillerValue? position = byValue ? SingleElement(inner) : inner;
        return position is null ? null : PositionalAccess(baseValue, position, byValue);
    }

    private static MillerValue? SingleElement(MillerValue value) =>
        value.Kind == MillerValueKind.Array && value.ArrayValue.Count == 1 ? value.ArrayValue[0] : null;

    private static MillerValue? PositionalAccess(MillerValue baseValue, MillerValue position, bool byValue)
    {
        if (position.Kind != MillerValueKind.Int)
        {
            return NotAnIntPosition(position);
        }

        if (baseValue.Kind is not (MillerValueKind.Array or MillerValueKind.Map))
        {
            return null;
        }

        return byValue ? PositionalValue(baseValue, position.IntValue) : PositionalName(baseValue, position.IntValue);
    }

    private static MillerValue IndexString(MillerValue value, MillerValue index)
    {
        if (index.Kind != MillerValueKind.Int)
        {
            return MillerError.Because($"unacceptable non-int index value {index} of type {index.TypeName} on base value {value}");
        }

        string text = value.OutputText;
        int length = text.EnumerateRunes().Count();
        int? position = DslIndexing.UnaliasIndex(length, index.IntValue);
        return position is null
            ? MillerError.Because($"cannot index base string {value} of length {length} with out-of-bounds index {index.IntValue}")
            : MillerValue.FromString(RuneAt(text, position.Value));
    }

    private static string RuneAt(string text, int position) => text.EnumerateRunes().ElementAt(position).ToString();

    private static long? SliceBound(MillerValue bound, long whenEmpty) => bound.Kind switch
    {
        MillerValueKind.Int => bound.IntValue,
        MillerValueKind.Empty => whenEmpty,
        _ => null,
    };

    private static int UnaliasRaw(int length, long index)
    {
        if (index >= 1)
        {
            return (int)Math.Min(index - 1, int.MaxValue);
        }

        return index <= -1 ? (int)Math.Max(index + length, int.MinValue) : -1;
    }
}
