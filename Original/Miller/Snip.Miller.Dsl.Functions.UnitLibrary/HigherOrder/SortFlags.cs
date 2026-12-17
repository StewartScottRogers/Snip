namespace Snip.Miller.Dsl.Functions.HigherOrderFunctions;

/// <summary>
/// The flag string <c>sort</c> takes as its second argument, decoded as Miller's <c>decodeSortFlags</c>
/// does: <c>n</c> numerical (the default), <c>f</c> lexical, <c>c</c> case-folded, <c>t</c> natural,
/// <c>r</c> reversed and <c>v</c> by map value; the last order letter wins and other characters are ignored.
/// </summary>
/// <param name="Order">The order the flags pick.</param>
/// <param name="Reverse">Whether the order is reversed.</param>
/// <param name="ByMapValue">Whether a map sorts by its values rather than its keys.</param>
internal sealed record SortFlags(SortOrder Order, bool Reverse, bool ByMapValue)
{
    /// <summary>The order letters, at the index of the <see cref="SortOrder"/> each picks.</summary>
    private const string OrderLetters = "nfct";

    /// <summary>Decodes a flag string.</summary>
    /// <param name="flags">The flag string; empty for the defaults.</param>
    /// <returns>The flags.</returns>
    public static SortFlags Decode(string flags)
    {
        SortOrder order = SortOrder.Numerical;
        foreach (char flag in flags)
        {
            int index = OrderLetters.IndexOf(flag, StringComparison.Ordinal);
            order = index < 0 ? order : (SortOrder)index;
        }

        return new SortFlags(order, flags.Contains('r', StringComparison.Ordinal), flags.Contains('v', StringComparison.Ordinal));
    }
}
