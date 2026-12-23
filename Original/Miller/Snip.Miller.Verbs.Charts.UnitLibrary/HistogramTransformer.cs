namespace Snip.Miller.Verbs.Charts;

/// <summary>Counts the named fields' values in bins between two given limits, and emits the histogram at the end.</summary>
/// <param name="fieldNames">The fields.</param>
/// <param name="bins">The bins.</param>
/// <param name="writer">Emits the histogram.</param>
internal sealed class HistogramTransformer(IReadOnlyList<string> fieldNames, HistogramBins bins, HistogramWriter writer) : IRecordTransformer
{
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
                throw new VerbStoppedException($"mlr histogram: cannot parse \"{MillerValueString.Of(value)}\" as float.\n");
            }

            bins.Add(fieldName, number);
        }
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink) => writer.Emit(bins, sink);
}
