namespace Snip.Miller.Records;

/// <summary>
/// Copies a map or an array with every map and array inside it, however deeply they nest: the ones still to be filled
/// are on the heap, not the call stack. Values that are neither are shared, since they never change.
/// </summary>
internal sealed class NestedValueCopier
{
    private readonly Stack<(MillerMap Source, MillerMap Copy)> maps = new();
    private readonly Stack<(IReadOnlyList<MillerValue> Source, MillerValue[] Copy)> arrays = new();

    /// <summary>Copies a value.</summary>
    /// <param name="value">The value.</param>
    /// <returns>A value that shares no map and no array with <paramref name="value"/>.</returns>
    public static MillerValue Copy(MillerValue value)
    {
        NestedValueCopier copier = new();
        MillerValue copy = copier.CopyUnfilled(value);
        copier.FillCopies();
        return copy;
    }

    private MillerValue CopyUnfilled(MillerValue value)
    {
        if (value.Kind == MillerValueKind.Map)
        {
            MillerMap copy = new();
            this.maps.Push((value.MapValue, copy));
            return MillerValue.FromMap(copy);
        }

        if (value.Kind == MillerValueKind.Array)
        {
            MillerValue[] copy = new MillerValue[value.ArrayValue.Count];
            this.arrays.Push((value.ArrayValue, copy));
            return MillerValue.FromArray(copy);
        }

        return value;
    }

    private void FillCopies()
    {
        while (this.maps.Count + this.arrays.Count > 0)
        {
            if (this.maps.TryPop(out (MillerMap Source, MillerMap Copy) map))
            {
                foreach (KeyValuePair<string, MillerValue> field in map.Source)
                {
                    map.Copy.Put(field.Key, this.CopyUnfilled(field.Value));
                }
            }

            if (this.arrays.TryPop(out (IReadOnlyList<MillerValue> Source, MillerValue[] Copy) array))
            {
                for (int index = 0; index < array.Copy.Length; index++)
                {
                    array.Copy[index] = this.CopyUnfilled(array.Source[index]);
                }
            }
        }
    }
}
