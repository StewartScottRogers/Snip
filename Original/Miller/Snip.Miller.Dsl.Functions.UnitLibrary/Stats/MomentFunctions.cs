namespace Snip.Miller.Dsl.Functions.StatsFunctions;

/// <summary>
/// Miller's power sums and the moments built on them: <c>sum</c>, <c>sum2</c>, <c>sum3</c>,
/// <c>sum4</c>, <c>mean</c>, <c>variance</c>, <c>stddev</c>, <c>meaneb</c>, <c>skewness</c> and
/// <c>kurtosis</c>, translated from <c>pkg/bifs/stats.go</c>.
/// </summary>
internal static class MomentFunctions
{
    /// <summary>Adds the moment functions to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        registry.Register("sum", StatsCollection.OverElements((elements, call) => SumOfPower(elements, 1, call.Context)));
        registry.Register("sum2", StatsCollection.OverElements((elements, call) => SumOfPower(elements, 2, call.Context)));
        registry.Register("sum3", StatsCollection.OverElements((elements, call) => SumOfPower(elements, 3, call.Context)));
        registry.Register("sum4", StatsCollection.OverElements((elements, call) => SumOfPower(elements, 4, call.Context)));
        registry.Register("mean", StatsCollection.OverElements(Mean));
        RegisterMoments(registry);
    }

    private static void RegisterMoments(MillerFunctionRegistry registry)
    {
        registry.Register("variance", StatsCollection.OverElements((elements, call) => FromVariance(elements, call.Context, (variance, _) => variance)));
        registry.Register("stddev", StatsCollection.OverElements((elements, call) => FromVariance(elements, call.Context, (variance, _) => Math.Sqrt(variance))));
        registry.Register("meaneb", StatsCollection.OverElements((elements, call) => FromVariance(elements, call.Context, (variance, n) => Math.Sqrt(variance / n))));
        registry.Register("skewness", StatsCollection.OverElements((elements, call) => FromHigherSums(elements, call.Context, Skewness)));
        registry.Register("kurtosis", StatsCollection.OverElements((elements, call) => FromHigherSums(elements, call.Context, Kurtosis)));
    }

    /// <summary>Sums each element raised to <paramref name="power"/> with Miller's <c>+</c> and <c>*</c>, from int 0.</summary>
    private static MillerValue SumOfPower(IReadOnlyList<MillerValue> elements, int power, MillerFunctionContext context)
    {
        MillerValue sum = MillerValue.FromInt(0);
        foreach (MillerValue element in elements)
        {
            sum = StatsCollection.Plus(sum, Power(element, power, context), context);
        }

        return sum;
    }

    private static MillerValue Power(MillerValue element, int power, MillerFunctionContext context) => power switch
    {
        1 => element,
        2 => StatsCollection.Times(element, element, context),
        3 => StatsCollection.Times(element, StatsCollection.Times(element, element, context), context),
        _ => Power(Power(element, 2, context), 2, context),
    };

    private static MillerValue Mean(IReadOnlyList<MillerValue> elements, MillerFunctionCall call) =>
        elements.Count == 0
            ? MillerValue.Empty
            : StatsCollection.Divide(SumOfPower(elements, 1, call.Context), MillerValue.FromInt(elements.Count), call.Context);

    /// <summary>
    /// Go's <c>BIF_finalize_variance</c> and what is built on it. Go checks the sums are numeric
    /// before the count, and panics when they are not; snip gives <c>(error)</c> there (ADR-0099).
    /// </summary>
    private static MillerValue FromVariance(IReadOnlyList<MillerValue> elements, MillerFunctionContext context, Func<double, long, double> finish)
    {
        if (!TryGetSums(elements, 2, context, out double[] sums))
        {
            return MillerValue.Error;
        }

        long n = elements.Count;
        if (n < 2)
        {
            return MillerValue.Empty;
        }

        double mean = sums[1] / n;
        double numerator = Math.Max(sums[2] - (mean * ((2.0 * sums[1]) - (n * mean))), 0.0);
        return MillerValue.FromFloat(finish(numerator / (n - 1), n));
    }

    /// <summary>Go's <c>BIF_finalize_skewness</c> and <c>BIF_finalize_kurtosis</c>, which check the count first.</summary>
    private static MillerValue FromHigherSums(IReadOnlyList<MillerValue> elements, MillerFunctionContext context, Func<double[], double, double> finish)
    {
        if (elements.Count < 2)
        {
            return MillerValue.Empty;
        }

        return TryGetSums(elements, 4, context, out double[] sums)
            ? MillerValue.FromFloat(finish(sums, elements.Count))
            : MillerValue.Error;
    }

    private static double Skewness(double[] sums, double n)
    {
        double mean = sums[1] / n;
        double numerator = (sums[3] - (mean * ((3.0 * sums[2]) - (2.0 * n * mean * mean)))) / n;
        double denominator = Math.Pow((sums[2] - (n * mean * mean)) / (n - 1.0), 1.5);
        return numerator / denominator;
    }

    private static double Kurtosis(double[] sums, double n)
    {
        double mean = sums[1] / n;
        double numerator = (sums[4] - (mean * ((4.0 * sums[3]) - (mean * ((6.0 * sums[2]) - (3.0 * n * mean * mean)))))) / n;
        double denominator = (sums[2] - (n * mean * mean)) / n;
        return (numerator / (denominator * denominator)) - 3.0;
    }

    /// <summary>Computes the power sums 1 to <paramref name="highestPower"/> (index 0 unused) as doubles.</summary>
    private static bool TryGetSums(IReadOnlyList<MillerValue> elements, int highestPower, MillerFunctionContext context, out double[] sums)
    {
        sums = new double[highestPower + 1];
        bool allNumeric = true;
        for (int power = 1; power <= highestPower; power++)
        {
            allNumeric &= StatsCollection.TryGetNumber(SumOfPower(elements, power, context), out sums[power]);
        }

        return allNumeric;
    }
}
