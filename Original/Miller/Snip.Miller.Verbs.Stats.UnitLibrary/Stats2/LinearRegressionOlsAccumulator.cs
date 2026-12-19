using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Stats.Stats2;

/// <summary>stats2's <c>linreg-ols</c>: <c>{x}_{y}_ols_m</c>, <c>_ols_b</c>, <c>_ols_n</c>, and <c>_ols_fit</c> with <c>--fit</c>.</summary>
/// <param name="prefix">The output fields' prefix, <c>{x}_{y}_</c>.</param>
internal sealed class LinearRegressionOlsAccumulator(string prefix) : IStats2Accumulator
{
    private readonly BivariateSums sums = new();
    private (double M, double B)? fit;

    /// <inheritdoc/>
    public void Ingest(double x, double y) => this.sums.Add(x, y);

    /// <inheritdoc/>
    public void Populate(MillerMap record)
    {
        if (this.sums.Count < 2)
        {
            record.Put(prefix + "ols_m", MillerValue.Empty);
            record.Put(prefix + "ols_b", MillerValue.Empty);
        }
        else
        {
            (double m, double b) = this.Solve();
            record.Put(prefix + "ols_m", MillerValue.FromFloat(m));
            record.Put(prefix + "ols_b", MillerValue.FromFloat(b));
        }

        record.Put(prefix + "ols_n", MillerValue.FromInt(this.sums.Count));
    }

    /// <inheritdoc/>
    public void Fit(double x, MillerMap record)
    {
        this.fit ??= this.Solve();
        record.Put(prefix + "ols_fit", this.sums.Count < 2 ? MillerValue.Empty : MillerValue.FromFloat((this.fit.Value.M * x) + this.fit.Value.B));
    }

    private (double M, double B) Solve() =>
        BivariateMath.LinearRegressionOls(this.sums.Count, this.sums.SumX, this.sums.SumX2, this.sums.SumXY, this.sums.SumY);
}
