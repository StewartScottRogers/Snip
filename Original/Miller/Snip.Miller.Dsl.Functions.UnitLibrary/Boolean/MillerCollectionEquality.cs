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
    public static bool AreEqual(MillerValue left, MillerValue right) =>
        left.Kind == MillerValueKind.Map ? MapsEqual(left.MapValue, right.MapValue) : ArraysEqual(left.ArrayValue, right.ArrayValue);

    /// <summary>
    /// Two arrays are equal when they have the same length and each pair of elements is <c>==</c>.
    /// Where an element pair gives an error, mlr 6.24.0 stops with an internal coding error; snip
    /// counts the arrays unequal.
    /// </summary>
    private static bool ArraysEqual(IReadOnlyList<MillerValue> left, IReadOnlyList<MillerValue> right)
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        for (int index = 0; index < left.Count; index++)
        {
            if (ComparisonFunctions.Relate(left[index], right[index], MillerRelation.Equal) != MillerValue.True)
            {
                return false;
            }
        }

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
