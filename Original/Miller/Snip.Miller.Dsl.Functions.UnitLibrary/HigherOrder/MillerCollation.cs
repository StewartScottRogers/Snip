namespace Snip.Miller.Dsl.Functions.HigherOrderFunctions;

/// <summary>
/// Miller's ordering across types (<c>mlrval.Cmp</c>, <c>pkg/mlrval/mlrval_cmp.go</c>): numbers, then
/// booleans, then empty and strings, then arrays, maps, errors and absent. Numbers compare by value,
/// booleans false before true, strings by their bytes; two arrays, two maps or two errors are equal.
/// </summary>
internal static class MillerCollation
{
    /// <summary>Compares two values as Miller's <c>Cmp</c> does.</summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns>Negative, zero or positive as <paramref name="left"/> sorts before, with or after <paramref name="right"/>.</returns>
    public static int Compare(MillerValue left, MillerValue right)
    {
        int leftRank = Rank(left.Kind);
        int rightRank = Rank(right.Kind);
        if (leftRank != rightRank)
        {
            return leftRank < rightRank ? -1 : 1;
        }

        return leftRank switch
        {
            0 => CompareNumbers(left, right),
            1 => left.BooleanValue.CompareTo(right.BooleanValue),
            2 => Math.Sign(string.CompareOrdinal(left.OutputText, right.OutputText)),
            _ => 0,
        };
    }

    private static int Rank(MillerValueKind kind) => kind switch
    {
        MillerValueKind.Int or MillerValueKind.Float => 0,
        MillerValueKind.Boolean => 1,
        MillerValueKind.Empty or MillerValueKind.String => 2,
        MillerValueKind.Array => 3,
        MillerValueKind.Map => 4,
        MillerValueKind.Error => 5,
        _ => 6,
    };

    private static int CompareNumbers(MillerValue left, MillerValue right)
    {
        if (left.Kind == MillerValueKind.Int && right.Kind == MillerValueKind.Int)
        {
            return left.IntValue.CompareTo(right.IntValue);
        }

        double leftNumber = AsDouble(left);
        double rightNumber = AsDouble(right);
        if (leftNumber < rightNumber)
        {
            return -1;
        }

        return leftNumber > rightNumber ? 1 : 0;
    }

    private static double AsDouble(MillerValue value) =>
        value.Kind == MillerValueKind.Int ? value.IntValue : value.FloatValue;
}
