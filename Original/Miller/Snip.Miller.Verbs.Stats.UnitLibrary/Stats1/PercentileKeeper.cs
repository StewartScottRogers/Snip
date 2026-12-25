using Snip.Miller.Records;
using Snip.Miller.Verbs.Stats.Values;

namespace Snip.Miller.Verbs.Stats.Stats1;

/// <summary>
/// Keeps every value of one field (in one group) for percentiles, as mlr 6.24.0's
/// <c>utils.PercentileKeeper</c>: sorted in Miller's order by Go's sort on demand, read without interpolation
/// (R's type 1) or with <c>-i</c> linearly interpolated (R's type 7).
/// </summary>
/// <param name="interpolate">Whether <c>-i</c> was given.</param>
/// <param name="cancellation">Stops the sort.</param>
internal sealed class PercentileKeeper(bool interpolate, CancellationToken cancellation)
{
    private readonly List<MillerValue> values = [];
    private bool sorted;

    /// <summary>Takes one value.</summary>
    /// <param name="value">The value.</param>
    public void Ingest(MillerValue value)
    {
        this.values.Add(value);
        this.sorted = false;
    }

    /// <summary>Forgets every value.</summary>
    public void Reset()
    {
        this.values.Clear();
        this.sorted = false;
    }

    /// <summary>Gives a percentile.</summary>
    /// <param name="percentile">The percentile, 0 to 100.</param>
    /// <returns>The value at the percentile, or empty when no values were taken.</returns>
    public MillerValue Emit(double percentile)
    {
        int count = this.values.Count;
        if (count == 0)
        {
            return MillerValue.Empty;
        }

        if (!this.sorted)
        {
            GoSliceSort.Sort(this.values, (left, right) => MillerCollation.Compare(left, right) < 0, cancellation);
            this.sorted = true;
        }

        return interpolate ? this.Interpolated(percentile, count) : this.values[NonInterpolatedIndex(percentile, count)];
    }

    private static int NonInterpolatedIndex(double percentile, int count)
    {
        return Math.Clamp((int)(percentile * count / 100.0), 0, count - 1);
    }

    private MillerValue Interpolated(double percentile, int count)
    {
        double findex = Math.Max((percentile / 100.0) * (count - 1), 0.0);
        int index = (int)Math.Floor(findex);
        if (index >= count - 1)
        {
            return this.values[index];
        }

        MillerValue fraction = MillerValue.FromFloat(findex - index);
        MillerValue difference = MillerArithmetic.Minus(this.values[index + 1], this.values[index]);
        return MillerArithmetic.Plus(this.values[index], MillerArithmetic.Times(fraction, difference));
    }
}
