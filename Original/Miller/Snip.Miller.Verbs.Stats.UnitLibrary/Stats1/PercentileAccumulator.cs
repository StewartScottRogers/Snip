using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Stats.Stats1;

/// <summary>
/// stats1's <c>p{n}</c> and <c>median</c>. Percentiles of one field in one group share one keeper,
/// so only the first of them made (the primary) feeds and resets it.
/// </summary>
/// <param name="keeper">The shared keeper.</param>
/// <param name="percentile">The percentile, 0 to 100.</param>
/// <param name="isPrimary">Whether this accumulator feeds the keeper.</param>
internal sealed class PercentileAccumulator(PercentileKeeper keeper, double percentile, bool isPrimary) : IStats1Accumulator
{
    /// <inheritdoc/>
    public void Ingest(MillerValue value)
    {
        if (isPrimary)
        {
            keeper.Ingest(value);
        }
    }

    /// <inheritdoc/>
    public MillerValue Emit() => keeper.Emit(percentile);

    /// <inheritdoc/>
    public void Reset()
    {
        if (isPrimary)
        {
            keeper.Reset();
        }
    }
}
