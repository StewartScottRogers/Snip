namespace Snip.Miller.Verbs.Charts;

/// <summary>
/// <c>histogram --auto</c>: holds the named fields' values, and at the end counts them in bins between the lowest and the
/// highest value of all the fields together, or between 0 and 1 when there are none.
/// </summary>
/// <param name="fieldNames">The fields. mlr collects and counts a field once for each time it is named, so one named twice counts each value four times.</param>
/// <param name="binCount">The number of bins.</param>
/// <param name="writer">Emits the histogram.</param>
internal sealed class AutoHistogramTransformer(IReadOnlyList<string> fieldNames, long binCount, HistogramWriter writer) : IRecordTransformer
{
    private readonly Dictionary<string, List<double>> valuesByField =
        fieldNames.Distinct(StringComparer.Ordinal).ToDictionary(name => name, _ => new List<double>(), StringComparer.Ordinal);

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        foreach (string fieldName in fieldNames)
        {
            MillerValue value = record.Get(fieldName);
            if (value.Kind is MillerValueKind.Absent or MillerValueKind.Empty)
            {
                continue;
            }

            if (!GoArithmetic.TryGetNumber(value, out double number))
            {
                throw new VerbStoppedException($"mlr: couldn't parse \"{MillerValueString.Of(value)}\" as number.");
            }

            this.valuesByField[fieldName].Add(number);
        }
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        ValueRange range = new();
        foreach (double value in fieldNames.SelectMany(fieldName => this.valuesByField[fieldName]))
        {
            range.Include(value);
        }

        HistogramBins bins = new(fieldNames, binCount, range.Low, range.HasNumbers ? range.High : 1);
        foreach (string fieldName in fieldNames)
        {
            foreach (double value in this.valuesByField[fieldName])
            {
                bins.Add(fieldName, value);
            }
        }

        writer.Emit(bins, sink);
    }
}
