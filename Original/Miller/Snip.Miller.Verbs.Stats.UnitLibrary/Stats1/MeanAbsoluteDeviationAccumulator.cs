using Snip.Miller.Records;
using Snip.Miller.Verbs.Stats.Values;

namespace Snip.Miller.Verbs.Stats.Stats1;

/// <summary>stats1's <c>mad</c>: the mean absolute deviation from the mean of the numeric values, in Miller's arithmetic.</summary>
internal sealed class MeanAbsoluteDeviationAccumulator : IStats1Accumulator
{
    private readonly List<MillerValue> samples = [];

    /// <inheritdoc/>
    public void Ingest(MillerValue value)
    {
        if (value.IsNumeric)
        {
            this.samples.Add(value);
        }
    }

    /// <inheritdoc/>
    public MillerValue Emit()
    {
        if (this.samples.Count == 0)
        {
            return MillerValue.Empty;
        }

        MillerValue count = MillerValue.FromInt(this.samples.Count);
        MillerValue mean = MillerArithmetic.Divide(Sum(this.samples), count);
        MillerValue deviations = Sum(this.samples.Select(sample => MillerArithmetic.AbsoluteValue(MillerArithmetic.Minus(mean, sample))));
        return MillerArithmetic.Divide(deviations, count);
    }

    /// <inheritdoc/>
    public void Reset() => this.samples.Clear();

    private static MillerValue Sum(IEnumerable<MillerValue> values) => values.Aggregate(MillerValue.FromInt(0), MillerArithmetic.Plus);
}
