namespace Snip.Miller.Verbs.Charts;

/// <summary>
/// The bins of <c>histogram</c> between two limits, with each field's counts. Only a bin that has counted a value takes
/// memory (ADR-0287).
/// </summary>
/// <param name="fieldNames">The fields.</param>
/// <param name="binCount">The number of bins.</param>
/// <param name="low">Where the first bin starts.</param>
/// <param name="high">Where the last bin ends.</param>
internal sealed class HistogramBins(IReadOnlyList<string> fieldNames, long binCount, double low, double high)
{
    private static readonly MillerValue Zero = MillerValue.FromInt(0);

    private readonly double binsPerUnit = binCount / (high - low);
    private readonly Dictionary<string, Dictionary<long, long>> countsByField =
        fieldNames.Distinct(StringComparer.Ordinal).ToDictionary(name => name, _ => new Dictionary<long, long>(), StringComparer.Ordinal);

    /// <summary>Gets the number of bins.</summary>
    public long Count => binCount;

    /// <summary>Gets where the first bin starts.</summary>
    public double Low => low;

    /// <summary>Gets where the last bin ends.</summary>
    public double High => high;

    /// <summary>Counts a value in its bin: from the low limit to the high one, which belongs to the last bin; any other is not counted.</summary>
    /// <param name="fieldName">The value's field.</param>
    /// <param name="value">The value.</param>
    /// <exception cref="VerbStoppedException">mlr computes a bin that is not there and panics.</exception>
    public void Add(string fieldName, double value)
    {
        if (value >= low && value < high)
        {
            this.AddToBin(fieldName, GoArithmetic.ToInt((value - low) * this.binsPerUnit));
        }
        else if (value == high)
        {
            this.AddToBin(fieldName, binCount - 1);
        }
    }

    /// <summary>Gives where a bin starts, which is where the bin before it ends.</summary>
    /// <param name="bin">The bin's index, or the number of bins for the last bin's end.</param>
    /// <returns>The value.</returns>
    public double StartOf(long bin) => low + (bin / this.binsPerUnit);

    /// <summary>Gives how many of a field's values a bin counted.</summary>
    /// <param name="fieldName">The field.</param>
    /// <param name="bin">The bin's index.</param>
    /// <returns>The count.</returns>
    public MillerValue CountIn(string fieldName, long bin) =>
        this.countsByField[fieldName].TryGetValue(bin, out long count) ? MillerValue.FromInt(count) : Zero;

    private void AddToBin(string fieldName, long bin)
    {
        if (bin < 0 || bin >= binCount)
        {
            throw GoPanic.IndexOutOfRange(bin, binCount);
        }

        Dictionary<long, long> counts = this.countsByField[fieldName];
        counts[bin] = counts.GetValueOrDefault(bin) + 1;
    }
}
