using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Stats.Stats2;

/// <summary>stats2's <c>r2</c>: <c>{x}_{y}_r2</c>, the square of Pearson's correlation. It has no fit.</summary>
/// <param name="prefix">The output fields' prefix, <c>{x}_{y}_</c>.</param>
internal sealed class RSquaredAccumulator(string prefix) : IStats2Accumulator
{
    private readonly BivariateSums sums = new();

    /// <inheritdoc/>
    public void Ingest(double x, double y) => this.sums.Add(x, y);

    /// <inheritdoc/>
    public void Populate(MillerMap record)
    {
        if (this.sums.Count < 2)
        {
            record.Put(prefix + "r2", MillerValue.Empty);
            return;
        }

        double n = this.sums.Count;
        double numerator = (n * this.sums.SumXY) - (this.sums.SumX * this.sums.SumY);
        numerator *= numerator;
        double denominator = ((n * this.sums.SumX2) - (this.sums.SumX * this.sums.SumX)) * ((n * this.sums.SumY2) - (this.sums.SumY * this.sums.SumY));
        record.Put(prefix + "r2", MillerValue.FromFloat(numerator / denominator));
    }

    /// <inheritdoc/>
    public void Fit(double x, MillerMap record)
    {
    }
}
