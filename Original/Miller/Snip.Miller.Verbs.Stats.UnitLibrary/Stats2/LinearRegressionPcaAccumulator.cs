using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Stats.Stats2;

/// <summary>
/// stats2's <c>linreg-pca</c>: <c>{x}_{y}_pca_m</c>, <c>_pca_b</c>, <c>_pca_n</c> and
/// <c>_pca_quality</c>; with <c>-v</c> also the eigenvalues and eigenvectors; with <c>--fit</c>
/// <c>_pca_fit</c>.
/// </summary>
/// <param name="prefix">The output fields' prefix, <c>{x}_{y}_</c>.</param>
/// <param name="verbose">Whether <c>-v</c> was given.</param>
internal sealed class LinearRegressionPcaAccumulator(string prefix, bool verbose) : IStats2Accumulator
{
    private static readonly string[] VerboseSuffixes = ["pca_eival1", "pca_eival2", "pca_eivec11", "pca_eivec12", "pca_eivec21", "pca_eivec22"];

    private readonly BivariateSums sums = new();
    private (double M, double B, double Quality)? fit;

    /// <inheritdoc/>
    public void Ingest(double x, double y) => this.sums.Add(x, y);

    /// <inheritdoc/>
    public void Populate(MillerMap record)
    {
        if (this.sums.Count < 2)
        {
            this.PopulateEmpty(record);
            return;
        }

        Eigensystem system = this.Eigensystem();
        (double m, double b, double quality) = this.Solve(system);
        record.Put(prefix + "pca_m", MillerValue.FromFloat(m));
        record.Put(prefix + "pca_b", MillerValue.FromFloat(b));
        record.Put(prefix + "pca_n", MillerValue.FromInt(this.sums.Count));
        record.Put(prefix + "pca_quality", MillerValue.FromFloat(quality));
        if (verbose)
        {
            double[] values = [system.Value1, system.Value2, system.Vector1X, system.Vector1Y, system.Vector2X, system.Vector2Y];
            for (int index = 0; index < values.Length; index++)
            {
                record.Put(prefix + VerboseSuffixes[index], MillerValue.FromFloat(values[index]));
            }
        }
    }

    /// <inheritdoc/>
    public void Fit(double x, MillerMap record)
    {
        // mlr writes an empty fit for fewer than two points, but never gets there: with one point the
        // covariance matrix is 0/0 and the eigensolver stops mlr first, as it does here.
        this.fit ??= this.Solve(this.Eigensystem());
        record.Put(prefix + "pca_fit", MillerValue.FromFloat((this.fit.Value.M * x) + this.fit.Value.B));
    }

    private void PopulateEmpty(MillerMap record)
    {
        IEnumerable<string> suffixes = ["pca_m", "pca_b", "pca_n", "pca_quality", .. verbose ? VerboseSuffixes : []];
        foreach (string suffix in suffixes)
        {
            record.Put(prefix + suffix, MillerValue.Empty);
        }
    }

    private Eigensystem Eigensystem()
    {
        double[,] q = BivariateMath.CovarianceMatrix(this.sums.Count, this.sums);
        return SymmetricMatrixEigensolver.Solve(q[0, 0], q[0, 1], q[1, 1]);
    }

    private (double M, double B, double Quality) Solve(Eigensystem system) =>
        BivariateMath.LinearRegressionPca(system, this.sums.SumX / this.sums.Count, this.sums.SumY / this.sums.Count);
}
