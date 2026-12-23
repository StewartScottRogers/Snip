namespace Snip.Miller.Dsl.Functions.StatsFunctions;

/// <summary>
/// Miller's <c>median</c>, <c>percentile</c> and <c>percentiles</c>, translated from
/// <c>pkg/bifs/stats.go</c> and <c>pkg/bifs/percentiles.go</c>. Where Go panics (an interpolated
/// percentile outside the array, a single percentile asked for as an array) snip gives
/// <c>(error)</c> (ADR-0108).
/// </summary>
internal static class PercentileFunctions
{
    /// <summary>Adds the percentile functions to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        registry.Register("median", call => Single(call, MillerValue.FromFloat(50.0), OptionalArgument(call, 1)));
        registry.Register("percentile", call => Single(call, call.Arguments[1], OptionalArgument(call, 2)));
        registry.Register("percentiles", call => Many(call, call.Arguments[1], OptionalArgument(call, 2)));
    }

    private static MillerValue? OptionalArgument(MillerFunctionCall call, int index) =>
        call.Arguments.Count > index ? call.Arguments[index] : null;

    private static MillerValue Single(MillerFunctionCall call, MillerValue percentile, MillerValue? options)
    {
        MillerValue outputs = Many(call, MillerValue.FromArray([percentile]), options);
        return outputs.Kind == MillerValueKind.Map ? outputs.MapValue.First().Value : outputs.Kind == MillerValueKind.Absent ? outputs : MillerValue.Error;
    }

    private static MillerValue Many(MillerFunctionCall call, MillerValue percentiles, MillerValue? options)
    {
        MillerValue collection = call.Arguments[0];
        if (!StatsCollection.TryGetElements(collection, out IReadOnlyList<MillerValue> elements, out MillerValue notCollection))
        {
            return notCollection;
        }

        return TryReadRequest(collection, percentiles, options, out PercentileOptions parsed)
            ? Compute(elements, percentiles, parsed, call.Context)
            : MillerValue.Error;
    }

    /// <summary>Checks the options, that a collection said to be sorted is an array, and that the percentiles are an array.</summary>
    private static bool TryReadRequest(MillerValue collection, MillerValue percentiles, MillerValue? options, out PercentileOptions parsed) =>
        PercentileOptions.TryParse(options, out parsed)
            && (!parsed.ArrayIsSorted || collection.Kind == MillerValueKind.Array)
            && percentiles.Kind == MillerValueKind.Array;

    private static MillerValue Compute(IReadOnlyList<MillerValue> elements, MillerValue percentiles, PercentileOptions parsed, MillerFunctionContext context)
    {
        IReadOnlyList<MillerValue> sorted = parsed.ArrayIsSorted ? elements : ShapeFunctions.SortCollection(elements);
        MillerValue[] outputs = [.. percentiles.ArrayValue.Select(percentile => Percentile(sorted, percentile, parsed.InterpolateLinearly, context))];
        return parsed.OutputArrayNotMap ? MillerValue.FromArray(outputs) : KeyedByPercentile(percentiles.ArrayValue, outputs);
    }

    private static MillerValue KeyedByPercentile(IReadOnlyList<MillerValue> percentiles, MillerValue[] outputs)
    {
        MillerMap map = new();
        for (int index = 0; index < outputs.Length; index++)
        {
            map.Put(MillerValueString.Of(percentiles[index]), outputs[index]);
        }

        return MillerValue.FromMap(map);
    }

    private static MillerValue Percentile(IReadOnlyList<MillerValue> sorted, MillerValue percentile, bool interpolate, MillerFunctionContext context)
    {
        if (!StatsCollection.TryGetNumber(percentile, out double p))
        {
            return MillerValue.Error;
        }

        if (sorted.Count == 0)
        {
            return MillerValue.Empty;
        }

        return interpolate ? Interpolated(sorted, p, context) : NonInterpolated(sorted, p);
    }

    /// <summary>Go's <c>GetPercentileNonInterpolated</c>: the element at <c>int(p*n/100)</c>, clamped to the array.</summary>
    private static MillerValue NonInterpolated(IReadOnlyList<MillerValue> sorted, double p)
    {
        long index = Math.Clamp(StatsCollection.ToGoInt(p * sorted.Count / 100.0), 0, sorted.Count - 1);
        return sorted[(int)index].DeepCopy();
    }

    /// <summary>Go's <c>GetPercentileLinearlyInterpolated</c>, with Miller's own arithmetic between the two neighbours.</summary>
    private static MillerValue Interpolated(IReadOnlyList<MillerValue> sorted, double p, MillerFunctionContext context)
    {
        int n = sorted.Count;
        double findex = p / 100.0 * (n - 1);
        findex = findex < 0.0 ? 0.0 : findex;
        long index = StatsCollection.ToGoInt(Math.Floor(findex));
        if (index < 0 || index > n - 1)
        {
            return MillerValue.Error;
        }

        if (index == n - 1)
        {
            return sorted[(int)index].DeepCopy();
        }

        MillerValue below = sorted[(int)index];
        MillerValue difference = StatsCollection.Minus(sorted[(int)index + 1], below, context);
        MillerValue fraction = MillerValue.FromFloat(findex - index);
        return StatsCollection.Plus(below, StatsCollection.Times(fraction, difference, context), context);
    }
}
