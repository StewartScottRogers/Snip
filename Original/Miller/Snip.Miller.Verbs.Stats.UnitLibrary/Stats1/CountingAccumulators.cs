using Snip.Miller.Records;
using Snip.Miller.Verbs.Stats.Values;

namespace Snip.Miller.Verbs.Stats.Stats1;

/// <summary>stats1's <c>count</c>: how many values.</summary>
internal sealed class CountAccumulator : IStats1Accumulator
{
    private long count;

    /// <inheritdoc/>
    public void Ingest(MillerValue value) => this.count++;

    /// <inheritdoc/>
    public MillerValue Emit() => MillerValue.FromInt(this.count);

    /// <inheritdoc/>
    public void Reset() => this.count = 0;
}

/// <summary>stats1's <c>null_count</c>: how many values are empty or JSON null.</summary>
internal sealed class NullCountAccumulator : IStats1Accumulator
{
    private long count;

    /// <inheritdoc/>
    public void Ingest(MillerValue value)
    {
        if (value.Kind is MillerValueKind.Empty or MillerValueKind.Null)
        {
            this.count++;
        }
    }

    /// <inheritdoc/>
    public MillerValue Emit() => MillerValue.FromInt(this.count);

    /// <inheritdoc/>
    public void Reset() => this.count = 0;
}

/// <summary>stats1's <c>distinct_count</c>: how many distinct texts (so 4.1 and 4.10 differ).</summary>
internal sealed class DistinctCountAccumulator : IStats1Accumulator
{
    private readonly HashSet<string> distinct = new(StringComparer.Ordinal);

    /// <inheritdoc/>
    public void Ingest(MillerValue value) => this.distinct.Add(MillerValueText.Of(value));

    /// <inheritdoc/>
    public MillerValue Emit() => MillerValue.FromInt(this.distinct.Count);

    /// <inheritdoc/>
    public void Reset() => this.distinct.Clear();
}

/// <summary>
/// stats1's <c>mode</c> and <c>antimode</c>: the most (or least) frequent text, the first seen
/// winning a tie, as a string.
/// </summary>
/// <param name="findLeastFrequent">Whether this is <c>antimode</c>.</param>
internal sealed class ModeAccumulator(bool findLeastFrequent) : IStats1Accumulator
{
    private readonly Dictionary<string, int> indexByText = new(StringComparer.Ordinal);
    private readonly List<(string Text, long Count)> counts = [];

    /// <inheritdoc/>
    public void Ingest(MillerValue value)
    {
        string text = MillerValueText.Of(value);
        if (this.indexByText.TryGetValue(text, out int index))
        {
            this.counts[index] = (text, this.counts[index].Count + 1);
            return;
        }

        this.indexByText.Add(text, this.counts.Count);
        this.counts.Add((text, 1));
    }

    /// <inheritdoc/>
    public MillerValue Emit()
    {
        string best = string.Empty;
        long bestCount = 0;
        foreach ((string text, long count) in this.counts)
        {
            if (best.Length == 0 || this.Beats(count, bestCount))
            {
                best = text;
                bestCount = count;
            }
        }

        return MillerValue.FromString(best);
    }

    /// <inheritdoc/>
    public void Reset()
    {
        this.indexByText.Clear();
        this.counts.Clear();
    }

    private bool Beats(long count, long bestCount) => findLeastFrequent ? count < bestCount : count > bestCount;
}
