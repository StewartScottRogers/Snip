namespace Snip.Miller.Dsl.Functions.StatsFunctions;

/// <summary>Miller's <c>minlen</c>, <c>maxlen</c>, <c>sort_collection</c> and <c>sparkline</c> over an array or a map.</summary>
internal static class ShapeFunctions
{
    private const string SparklineTicks = "\u2581\u2582\u2583\u2584\u2585\u2586\u2587\u2588";

    /// <summary>Adds the shape functions to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        registry.Register("minlen", StatsCollection.OverElements((elements, _) => Length(elements, Enumerable.Min)));
        registry.Register("maxlen", StatsCollection.OverElements((elements, _) => Length(elements, Enumerable.Max)));
        registry.Register("sort_collection", StatsCollection.OverElements((elements, _) => MillerValue.FromArray(SortCollection(elements))));
        registry.Register("sparkline", StatsCollection.OverElements((elements, _) => Sparkline(elements)));
    }

    /// <summary>Copies the elements and sorts them stably in Miller's collating order.</summary>
    /// <param name="elements">The elements to sort.</param>
    /// <returns>The sorted copies.</returns>
    public static MillerValue[] SortCollection(IReadOnlyList<MillerValue> elements) =>
        [.. elements.Select(element => element.DeepCopy()).OrderBy(element => element, MillerCollation.Comparer)];

    /// <summary>Picks the shortest or longest text length in code points, or empty for no elements.</summary>
    private static MillerValue Length(IReadOnlyList<MillerValue> elements, Func<IEnumerable<long>, long> pick) =>
        elements.Count == 0
            ? MillerValue.Empty
            : MillerValue.FromInt(pick(elements.Select(MillerValueString.CodePointLengthOf)));

    /// <summary>Go's <c>BIF_sparkline</c>: one of eight block characters per number, scaled from the lowest to the highest.</summary>
    private static MillerValue Sparkline(IReadOnlyList<MillerValue> elements)
    {
        double[] numbers = new double[elements.Count];
        for (int index = 0; index < numbers.Length; index++)
        {
            if (!StatsCollection.TryGetNumber(elements[index], out numbers[index]))
            {
                return MillerValue.Error;
            }
        }

        if (numbers.Length == 0)
        {
            return MillerValue.Empty;
        }

        (double low, double high) = RangeOf(numbers);
        return MillerValue.FromString(string.Concat(numbers.Select(number => SparklineTicks[TickIndex(number, low, high)])));
    }

    /// <summary>Gives the lowest and highest number, compared as Go does: a NaN after the first number leaves them alone, where <c>Enumerable.Min</c> would give it.</summary>
    private static (double Low, double High) RangeOf(double[] numbers)
    {
        double low = numbers[0];
        double high = numbers[0];
        foreach (double number in numbers)
        {
            low = number < low ? number : low;
            high = number > high ? number : high;
        }

        return (low, high);
    }

    private static int TickIndex(double number, double low, double high)
    {
        if (high == low)
        {
            return 0;
        }

        long index = StatsCollection.ToGoInt(((SparklineTicks.Length - 1) * (number - low) / (high - low)) + 0.5);
        return (int)Math.Clamp(index, 0, SparklineTicks.Length - 1);
    }
}
