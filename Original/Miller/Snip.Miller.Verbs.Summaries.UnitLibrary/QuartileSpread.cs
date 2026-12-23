namespace Snip.Miller.Verbs.Summaries;

/// <summary>
/// Computes the summarizers that quartiles give: the quartiles themselves, the interquartile range (<c>iqr</c>) and the
/// fences around it, in the DSL's arithmetic. The range and the fences of quartiles that are not numbers are empty.
/// </summary>
/// <param name="surroundings">Where the DSL's operators are found.</param>
internal sealed class QuartileSpread(VerbSurroundings surroundings)
{
    // The quartile each fence starts from, and how many interquartile ranges it lies above or below it.
    private static readonly Dictionary<string, (string Quartile, bool IsAbove, MillerValue Ranges)> Fences = new(StringComparer.Ordinal)
    {
        ["lof"] = ("p25", false, MillerValue.FromFloat(3.0)),
        ["lif"] = ("p25", false, MillerValue.FromFloat(1.5)),
        ["uif"] = ("p75", true, MillerValue.FromFloat(1.5)),
        ["uof"] = ("p75", true, MillerValue.FromFloat(3.0)),
    };

    private readonly VerbBuiltInFunction plus = surroundings.FindFunction("+", 2);
    private readonly VerbBuiltInFunction minus = surroundings.FindFunction("-", 2);
    private readonly VerbBuiltInFunction times = surroundings.FindFunction("*", 2);

    /// <summary>Computes one summarizer.</summary>
    /// <param name="summarizer"><c>p25</c>, <c>median</c>, <c>p75</c>, <c>iqr</c>, <c>lof</c>, <c>lif</c>, <c>uif</c> or <c>uof</c>.</param>
    /// <param name="quartile">Gives <c>p25</c>, <c>median</c> or <c>p75</c>.</param>
    /// <returns>The value.</returns>
    public MillerValue Compute(string summarizer, Func<string, MillerValue> quartile)
    {
        if (summarizer == "iqr")
        {
            return this.InterquartileRange(quartile);
        }

        return Fences.TryGetValue(summarizer, out (string Quartile, bool IsAbove, MillerValue Ranges) fence)
            ? this.Fence(quartile(fence.Quartile), fence.IsAbove ? this.plus : this.minus, fence.Ranges, this.InterquartileRange(quartile))
            : quartile(summarizer);
    }

    private MillerValue InterquartileRange(Func<string, MillerValue> quartile)
    {
        MillerValue first = quartile("p25");
        MillerValue third = quartile("p75");
        return first.IsNumeric && third.IsNumeric ? this.minus(third, first) : MillerValue.Empty;
    }

    private MillerValue Fence(MillerValue start, VerbBuiltInFunction direction, MillerValue ranges, MillerValue interquartileRange) =>
        interquartileRange.IsNumeric ? direction(start, this.times(ranges, interquartileRange)) : MillerValue.Empty;
}
