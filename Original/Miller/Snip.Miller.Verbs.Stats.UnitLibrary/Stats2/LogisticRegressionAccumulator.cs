using Snip.Miller.Records;
using Snip.Miller.Verbs.Stats.Values;

namespace Snip.Miller.Verbs.Stats.Stats2;

/// <summary>stats2's <c>logireg</c>: <c>{x}_{y}_logistic_m</c>, <c>_logistic_b</c>, <c>_logistic_n</c>, and <c>_logistic_fit</c> with <c>--fit</c>.</summary>
/// <param name="prefix">The output fields' prefix, <c>{x}_{y}_</c>.</param>
/// <param name="cancellation">Stops the fit.</param>
internal sealed class LogisticRegressionAccumulator(string prefix, CancellationToken cancellation) : IStats2Accumulator
{
    private readonly List<double> xs = [];
    private readonly List<double> ys = [];
    private (double M, double B)? fit;

    /// <inheritdoc/>
    public void Ingest(double x, double y)
    {
        this.xs.Add(x);
        this.ys.Add(y);
    }

    /// <inheritdoc/>
    public void Populate(MillerMap record)
    {
        if (this.xs.Count < 2)
        {
            record.Put(prefix + "logistic_m", MillerValue.Empty);
            record.Put(prefix + "logistic_b", MillerValue.Empty);
        }
        else
        {
            (double m, double b) = BivariateMath.LogisticRegression(this.xs, this.ys, cancellation);
            record.Put(prefix + "logistic_m", MillerValue.FromFloat(m));
            record.Put(prefix + "logistic_b", MillerValue.FromFloat(b));
        }

        record.Put(prefix + "logistic_n", MillerValue.FromInt(this.xs.Count));
    }

    /// <inheritdoc/>
    public void Fit(double x, MillerMap record)
    {
        this.fit ??= BivariateMath.LogisticRegression(this.xs, this.ys, cancellation);
        double probability = 1.0 / (1.0 + GoMath.Exp((-this.fit.Value.M * x) - this.fit.Value.B));
        record.Put(prefix + "logistic_fit", this.xs.Count < 2 ? MillerValue.Empty : MillerValue.FromFloat(probability));
    }
}
