using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Stats.Values;

/// <summary>
/// Miller's total order on values, as its sorting comparator (<c>mlrval.Cmp</c>): numbers, then
/// booleans, then empty and strings, then arrays, maps, errors, JSON null and absent. Numbers
/// compare by value, booleans false first, empty and strings by their text.
/// </summary>
internal static class MillerCollation
{
    // The rank of each MillerValueKind in its declared order: absent, empty, error, string, int, float, boolean, map, array, null.
    private static readonly int[] RankByKind = [7, 2, 5, 2, 0, 0, 1, 4, 3, 6];

    /// <summary>Compares two values.</summary>
    /// <param name="left">The left value.</param>
    /// <param name="right">The right value.</param>
    /// <returns>Negative, zero or positive as <paramref name="left"/> sorts before, with or after <paramref name="right"/>.</returns>
    public static int Compare(MillerValue left, MillerValue right)
    {
        int leftRank = RankByKind[(int)left.Kind];
        int rightRank = RankByKind[(int)right.Kind];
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

    private static int CompareNumbers(MillerValue left, MillerValue right)
    {
        if (left.Kind == MillerValueKind.Int && right.Kind == MillerValueKind.Int)
        {
            return left.IntValue.CompareTo(right.IntValue);
        }

        double a = MillerArithmetic.ToDouble(left);
        double b = MillerArithmetic.ToDouble(right);
        if (a < b)
        {
            return -1;
        }

        return a > b ? 1 : 0;
    }
}
