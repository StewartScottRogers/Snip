namespace Snip.Miller.Verbs.Tallies;

/// <summary>The values of one field in one group, and the rank of a value among them (<c>PercentileKeeper.EmitRank</c>).</summary>
/// <param name="order">The order of the values.</param>
internal sealed class ValueRanks(CollatingOrder order)
{
    private readonly List<MillerValue> values = [];
    private IReadOnlyList<MillerValue>? sorted;

    /// <summary>Takes a value; every value is taken before the first rank is asked for.</summary>
    /// <param name="value">The value.</param>
    public void Add(MillerValue value) => this.values.Add(value);

    /// <summary>Gives the standard competition rank: one more than the number of values before <paramref name="value"/>.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The rank.</returns>
    public long RankOf(MillerValue value)
    {
        this.sorted ??= order.Sorted(this.values);
        int low = 0;
        int high = this.sorted.Count;
        while (low < high)
        {
            int middle = (low + high) / 2;
            if (order.IsBefore(this.sorted[middle], value))
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low + 1;
    }
}
