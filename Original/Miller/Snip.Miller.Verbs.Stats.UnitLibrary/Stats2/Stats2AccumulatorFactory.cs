namespace Snip.Miller.Verbs.Stats.Stats2;

/// <summary>Makes stats2 accumulators by name: <c>linreg-ols</c>, <c>linreg-pca</c>, <c>r2</c>, <c>logireg</c>, <c>corr</c>, <c>cov</c> and <c>covx</c>.</summary>
internal static class Stats2AccumulatorFactory
{
    private static readonly Dictionary<string, Func<string, string, bool, CancellationToken, IStats2Accumulator>> Makers = new(StringComparer.Ordinal)
    {
        ["linreg-ols"] = (x, y, _, _) => new LinearRegressionOlsAccumulator($"{x}_{y}_"),
        ["linreg-pca"] = (x, y, verbose, _) => new LinearRegressionPcaAccumulator($"{x}_{y}_", verbose),
        ["r2"] = (x, y, _, _) => new RSquaredAccumulator($"{x}_{y}_"),
        ["logireg"] = (x, y, _, cancellation) => new LogisticRegressionAccumulator($"{x}_{y}_", cancellation),
        ["corr"] = (x, y, _, _) => new CorrelationAccumulator($"{x}_{y}_", correlate: true),
        ["cov"] = (x, y, _, _) => new CorrelationAccumulator($"{x}_{y}_", correlate: false),
        ["covx"] = (x, y, _, _) => new CovarianceMatrixAccumulator(x, y),
    };

    /// <summary>Tells whether mlr knows an accumulator name.</summary>
    /// <param name="accumulatorName">The name.</param>
    /// <returns><see langword="true"/> when known.</returns>
    public static bool IsKnown(string accumulatorName) => Makers.ContainsKey(accumulatorName);

    /// <summary>Makes an accumulator.</summary>
    /// <param name="accumulatorName">A name <see cref="IsKnown"/> accepts.</param>
    /// <param name="xName">The first field's name.</param>
    /// <param name="yName">The second field's name.</param>
    /// <param name="verbose">Whether <c>-v</c> was given.</param>
    /// <param name="cancellation">Stops a fit that takes many steps.</param>
    /// <returns>The accumulator.</returns>
    public static IStats2Accumulator Make(string accumulatorName, string xName, string yName, bool verbose, CancellationToken cancellation) =>
        Makers[accumulatorName](xName, yName, verbose, cancellation);
}
