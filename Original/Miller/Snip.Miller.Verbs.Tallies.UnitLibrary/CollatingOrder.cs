namespace Snip.Miller.Verbs.Tallies;

/// <summary>
/// Miller's order over values of every type (<c>mlrval.LessThan</c>): numbers, booleans, text, then the rest. The DSL's
/// <c>&lt;</c> compares a number with text as text, so only <c>sort</c> gives this order.
/// </summary>
/// <param name="surroundings">Where the DSL's <c>sort</c> and <c>&lt;</c> come from.</param>
internal sealed class CollatingOrder(VerbSurroundings surroundings)
{
    private static readonly MillerValue ByMapValue = MillerValue.FromString("v");

    private readonly VerbBuiltInFunction sortArray = surroundings.FindFunction("sort", 1);
    private readonly VerbBuiltInFunction sortWithFlags = surroundings.FindFunction("sort", 2);
    private readonly VerbBuiltInFunction isLess = surroundings.FindFunction("<", 2);

    /// <summary>Sorts values as Go's <c>sort.Slice</c> leaves them.</summary>
    /// <param name="values">The values.</param>
    /// <returns>The values in order.</returns>
    public IReadOnlyList<MillerValue> Sorted(IReadOnlyList<MillerValue> values) => this.sortArray(MillerValue.FromArray(values)).ArrayValue;

    /// <summary>Tells whether one value comes strictly before another; NaN comes neither before nor after a number.</summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns>Whether <paramref name="left"/> comes before <paramref name="right"/>.</returns>
    public bool IsBefore(MillerValue left, MillerValue right) =>
        left.IsNumeric && right.IsNumeric ? this.isLess(left, right).BooleanValue : this.SortMovesAhead(left, right);

    /// <summary>Sorts the pair right, left: left moves ahead only when it is strictly less.</summary>
    private bool SortMovesAhead(MillerValue left, MillerValue right)
    {
        MillerMap pair = new();
        pair.Put("right", right);
        pair.Put("left", left);
        return this.sortWithFlags(MillerValue.FromMap(pair), ByMapValue).MapValue.Names[0] == "left";
    }
}
