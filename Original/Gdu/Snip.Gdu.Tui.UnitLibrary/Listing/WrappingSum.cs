namespace Snip.Gdu.Tui.Listing;

/// <summary>Adds up sizes as gdu does: a sum too large for an int64 wraps around, where .NET's <c>Sum</c> throws. An export can hold any sizes.</summary>
internal static class WrappingSum
{
    /// <summary>Adds up a number of each item.</summary>
    /// <typeparam name="T">What the items are.</typeparam>
    /// <param name="items">The items.</param>
    /// <param name="number">The number of one.</param>
    /// <returns>The sum.</returns>
    public static long Of<T>(IEnumerable<T> items, Func<T, long> number) => items.Aggregate(0L, (sum, item) => unchecked(sum + number(item)));
}
