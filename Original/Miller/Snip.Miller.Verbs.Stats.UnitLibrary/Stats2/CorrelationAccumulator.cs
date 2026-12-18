using Snip.Miller.Records;
using Snip.Miller.Verbs.Stats.Stats1;

namespace Snip.Miller.Verbs.Stats.Stats2;

/// <summary>stats2's <c>corr</c> and <c>cov</c>: <c>{x}_{y}_corr</c> or <c>{x}_{y}_cov</c>. They have no fit.</summary>
/// <param name="prefix">The output fields' prefix, <c>{x}_{y}_</c>.</param>
/// <param name="correlate">Whether this is <c>corr</c> rather than <c>cov</c>.</param>
internal sealed class CorrelationAccumulator(string prefix, bool correlate) : IStats2Accumulator
{
    private readonly BivariateSums sums = new();

    /// <inheritdoc/>
    public void Ingest(double x, double y) => this.sums.Add(x, y);

    /// <inheritdoc/>
    public void Populate(MillerMap record)
    {
        string name = prefix + (correlate ? "corr" : "cov");
        if (this.sums.Count < 2)
        {
            record.Put(name, MillerValue.Empty);
            return;
        }

        double output = BivariateMath.Covariance(this.sums.Count, this.sums.SumX, this.sums.SumY, this.sums.SumXY);
        if (correlate)
        {
            double sigmaX = Math.Sqrt(MillerMoments.Variance(this.sums.Count, this.sums.SumX, this.sums.SumX2));
            double sigmaY = Math.Sqrt(MillerMoments.Variance(this.sums.Count, this.sums.SumY, this.sums.SumY2));
            output = output / sigmaX / sigmaY;
        }

        record.Put(name, MillerValue.FromFloat(output));
    }

    /// <inheritdoc/>
    public void Fit(double x, MillerMap record)
    {
    }
}
