using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Stats.Stats2;

/// <summary>stats2's <c>covx</c>: the covariance matrix as <c>{x}_{x}_covx</c>, <c>{x}_{y}_covx</c>, <c>{y}_{x}_covx</c> and <c>{y}_{y}_covx</c>. It has no fit.</summary>
/// <param name="xName">The first field's name.</param>
/// <param name="yName">The second field's name.</param>
internal sealed class CovarianceMatrixAccumulator(string xName, string yName) : IStats2Accumulator
{
    private readonly BivariateSums sums = new();

    /// <inheritdoc/>
    public void Ingest(double x, double y) => this.sums.Add(x, y);

    /// <inheritdoc/>
    public void Populate(MillerMap record)
    {
        string[] names = [$"{xName}_{xName}_covx", $"{xName}_{yName}_covx", $"{yName}_{xName}_covx", $"{yName}_{yName}_covx"];
        if (this.sums.Count < 2)
        {
            foreach (string name in names)
            {
                record.Put(name, MillerValue.Empty);
            }

            return;
        }

        double[,] q = BivariateMath.CovarianceMatrix(this.sums.Count, this.sums);
        record.Put(names[0], MillerValue.FromFloat(q[0, 0]));
        record.Put(names[1], MillerValue.FromFloat(q[0, 1]));
        record.Put(names[2], MillerValue.FromFloat(q[1, 0]));
        record.Put(names[3], MillerValue.FromFloat(q[1, 1]));
    }

    /// <inheritdoc/>
    public void Fit(double x, MillerMap record)
    {
    }
}
