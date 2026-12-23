namespace Snip.Miller.Dsl.Functions.BooleanFunctions;

/// <summary>
/// Miller's comparison operators when an operand is JSON null, as mlr 6.24.0 answers them. Null sorts after
/// every scalar and error and before absent. An array or a map is not ordered against it and gives absent, but
/// for <c>&gt;</c> and <c>&gt;=</c> with the array or map on the left, which give false.
/// </summary>
internal static class NullComparison
{
    /// <summary>Tells whether an operand is JSON null.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns><see langword="true"/> when either is.</returns>
    public static bool Applies(MillerValue left, MillerValue right) => IsNull(left) || IsNull(right);

    /// <summary>Gives <c>a &lt; b</c>, <c>a &lt;= b</c>, <c>a &gt; b</c> or <c>a &gt;= b</c> where an operand is null.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <param name="relation">The ordering relation to test.</param>
    /// <returns>A boolean, always false when the left operand is bytes, or absent.</returns>
    public static MillerValue Order(MillerValue left, MillerValue right, MillerRelation relation)
    {
        if (left.Kind == MillerValueKind.Bytes)
        {
            return MillerValue.False;
        }

        if (IsUnorderedCollection(left, right, relation))
        {
            return MillerValue.Absent;
        }

        return MillerValue.FromBoolean(!IsCollection(left) && ComparisonFunctions.Holds(relation, Rank(left), Rank(right)));
    }

    /// <summary>Gives <c>a &lt;=&gt; b</c> where an operand is null.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns>0 for two nulls, 1 when the left sorts after the right, and mlr's <c>true</c>, not -1, when it sorts before (-1 when it is bytes); absent beside an array or a map.</returns>
    public static MillerValue Compare(MillerValue left, MillerValue right)
    {
        if (IsCollection(left) || IsCollection(right))
        {
            return MillerValue.Absent;
        }

        int order = Rank(left).CompareTo(Rank(right));
        return order < 0 && left.Kind != MillerValueKind.Bytes ? MillerValue.True : MillerValue.FromInt(order);
    }

    private static bool IsUnorderedCollection(MillerValue left, MillerValue right, MillerRelation relation) =>
        IsCollection(right) || (IsCollection(left) && relation is MillerRelation.Less or MillerRelation.LessOrEqual);

    private static bool IsNull(MillerValue value) => value.Kind == MillerValueKind.Null;

    private static bool IsCollection(MillerValue value) => value.Kind is MillerValueKind.Map or MillerValueKind.Array;

    private static int Rank(MillerValue value) => value.Kind switch
    {
        MillerValueKind.Null => 1,
        MillerValueKind.Absent => 2,
        _ => 0,
    };
}
