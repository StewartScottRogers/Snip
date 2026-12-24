namespace Snip.Miller.Dsl.Functions.BooleanFunctions;

/// <summary>
/// Whether two maps or two arrays are equal under <c>==</c>, as mlr 6.24.0 decides it: two arrays
/// element by element with <c>==</c> (<c>eq_b_aa</c> in <c>pkg/bifs/cmp.go</c>); two maps by key, with
/// the collating comparison of <c>pkg/mlrval/mlrval_cmp.go</c>, under which a number never equals a
/// string, and any two maps, any two arrays, any two errors are alike.
/// </summary>
internal static class MillerCollectionEquality
{
    /// <summary>Gives whether two maps, or two arrays, are equal.</summary>
    /// <param name="left">A map or an array.</param>
    /// <param name="right">A value of the same kind.</param>
    /// <returns>Whether they are equal.</returns>
    /// <exception cref="MillerArrayComparisonException">A pair of elements of two arrays gives an error, where mlr stops.</exception>
    public static bool AreEqual(MillerValue left, MillerValue right) =>
        left.Kind == MillerValueKind.Map ? MapsEqual(left.MapValue, right.MapValue) : ArraysEqual(left.ArrayValue, right.ArrayValue);

    /// <summary>
    /// Two arrays are equal when they have the same length and each pair of elements is <c>==</c>.
    /// The pairs are taken in order, an inner array's before those after it, because mlr 6.24.0 stops at the first that
    /// gives an error but never reaches one past a difference. The arrays part-way through are on the heap, not the call
    /// stack, so they may nest to any depth; two maps never compare the maps and arrays inside them.
    /// </summary>
    private static bool ArraysEqual(IReadOnlyList<MillerValue> left, IReadOnlyList<MillerValue> right)
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        Stack<IEnumerator<(MillerValue Left, MillerValue Right)>> open = new([left.Zip(right).GetEnumerator()]);
        while (open.TryPeek(out IEnumerator<(MillerValue Left, MillerValue Right)>? innermost))
        {
            if (!innermost.MoveNext())
            {
                open.Pop().Dispose();
            }
            else if (!MayBeEqual(innermost.Current.Left, innermost.Current.Right, open))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Compares two elements; two arrays of one length are added to <paramref name="open"/>, to be compared next.</summary>
    private static bool MayBeEqual(MillerValue left, MillerValue right, Stack<IEnumerator<(MillerValue Left, MillerValue Right)>> open)
    {
        if (left.Kind != MillerValueKind.Array || right.Kind != MillerValueKind.Array)
        {
            MillerValue equal = ComparisonFunctions.Relate(left, right, MillerRelation.Equal);
            return equal.Kind == MillerValueKind.Error ? throw new MillerArrayComparisonException() : equal == MillerValue.True;
        }

        if (left.ArrayValue.Count != right.ArrayValue.Count)
        {
            return false;
        }

        open.Push(left.ArrayValue.Zip(right.ArrayValue).GetEnumerator());
        return true;
    }

    private static bool MapsEqual(MillerMap left, MillerMap right)
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        foreach (KeyValuePair<string, MillerValue> entry in left)
        {
            if (!right.Contains(entry.Key) || !Collate(entry.Value, right.Get(entry.Key)))
            {
                return false;
            }
        }

        return true;
    }

    private static bool Collate(MillerValue left, MillerValue right)
    {
        if (left.IsNumeric && right.IsNumeric)
        {
            return ComparisonFunctions.Compare(left, right).IntValue == 0;
        }

        return Family(left.Kind) == Family(right.Kind) && SameWithinFamily(left, right);
    }

    private static bool SameWithinFamily(MillerValue left, MillerValue right) => left.Kind switch
    {
        MillerValueKind.String or MillerValueKind.Empty => left.OutputText == right.OutputText,
        MillerValueKind.Boolean => left.BooleanValue == right.BooleanValue,
        MillerValueKind.Bytes => left.BytesValue.Span.SequenceEqual(right.BytesValue.Span),
        _ => true,
    };

    private static MillerValueKind Family(MillerValueKind kind) =>
        kind == MillerValueKind.Empty ? MillerValueKind.String : kind;
}
