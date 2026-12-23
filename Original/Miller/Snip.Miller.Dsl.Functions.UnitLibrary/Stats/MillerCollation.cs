using System.Text;

namespace Snip.Miller.Dsl.Functions.StatsFunctions;

/// <summary>
/// Orders values as Go's <c>mlrval.LessThan</c> does (<c>pkg/mlrval/mlrval_cmp.go</c>): numbers
/// (numerically), then booleans (false first), then empty and strings (by UTF-8 bytes), then bytes (byte by
/// byte), then arrays, maps, functs, errors, JSON null and absent, with values of those last six kinds all equal
/// to their own kind.
/// </summary>
internal static class MillerCollation
{
    // Indexed by MillerValueKind: Absent, Empty, Error, String, Int, Float, Boolean, Map, Array, Null, Bytes, Function.
    private static readonly int[] Ranks = [9, 2, 7, 2, 0, 0, 1, 5, 4, 8, 3, 6];

    /// <summary>Gets a comparer that orders values as Miller's <c>sort_collection</c> does.</summary>
    public static IComparer<MillerValue> Comparer { get; } = Comparer<MillerValue>.Create(Compare);

    /// <summary>Compares two values in Miller's collating order.</summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns>Negative, zero or positive as <paramref name="left"/> sorts before, with or after <paramref name="right"/>.</returns>
    public static int Compare(MillerValue left, MillerValue right)
    {
        int leftRank = Ranks[(int)left.Kind];
        int rightRank = Ranks[(int)right.Kind];
        if (leftRank != rightRank)
        {
            return leftRank.CompareTo(rightRank);
        }

        return leftRank switch
        {
            0 => CompareNumbers(left, right),
            1 => left.BooleanValue.CompareTo(right.BooleanValue),
            2 => Encoding.UTF8.GetBytes(left.OutputText).AsSpan().SequenceCompareTo(Encoding.UTF8.GetBytes(right.OutputText)),
            3 => left.BytesValue.Span.SequenceCompareTo(right.BytesValue.Span),
            _ => 0,
        };
    }

    private static int CompareNumbers(MillerValue left, MillerValue right)
    {
        if (left.Kind == MillerValueKind.Int && right.Kind == MillerValueKind.Int)
        {
            return left.IntValue.CompareTo(right.IntValue);
        }

        StatsCollection.TryGetNumber(left, out double a);
        StatsCollection.TryGetNumber(right, out double b);
        return a < b ? -1 : a > b ? 1 : 0;
    }
}
