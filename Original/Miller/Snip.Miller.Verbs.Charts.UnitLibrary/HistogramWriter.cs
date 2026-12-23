namespace Snip.Miller.Verbs.Charts;

/// <summary>Emits a histogram: one record for each bin, or with <c>-s</c> one record with a sparkline for each field.</summary>
/// <param name="fieldNames">The fields.</param>
/// <param name="outputPrefix">What every output field's name starts with.</param>
/// <param name="drawSparkline">The DSL's <c>sparkline</c>, or <see langword="null"/> for a record for each bin.</param>
internal sealed class HistogramWriter(IReadOnlyList<string> fieldNames, string outputPrefix, VerbBuiltInFunction? drawSparkline)
{
    /// <summary>Emits the histogram.</summary>
    /// <param name="bins">The bins, with their counts.</param>
    /// <param name="sink">Receives the records, one at a time.</param>
    public void Emit(HistogramBins bins, IRecordSink sink)
    {
        if (drawSparkline is null)
        {
            this.EmitBins(bins, sink);
            return;
        }

        foreach (string fieldName in fieldNames)
        {
            MillerValue[] counts = new MillerValue[bins.Count];
            for (int bin = 0; bin < counts.Length; bin++)
            {
                counts[bin] = bins.CountIn(fieldName, bin);
            }

            MillerMap record = new();
            record.Put(outputPrefix + "field", MillerValue.FromString(fieldName));
            record.Put(outputPrefix + "lo", MillerValue.FromFloat(bins.Low));
            record.Put(outputPrefix + "hi", MillerValue.FromFloat(bins.High));
            record.Put(outputPrefix + "sparkline", drawSparkline(MillerValue.FromArray(counts)));
            sink.Emit(record);
        }
    }

    private void EmitBins(HistogramBins bins, IRecordSink sink)
    {
        for (long bin = 0; bin < bins.Count; bin++)
        {
            MillerMap record = new();
            record.Put(outputPrefix + "bin_lo", MillerValue.FromFloat(bins.StartOf(bin)));
            record.Put(outputPrefix + "bin_hi", MillerValue.FromFloat(bins.StartOf(bin + 1)));
            foreach (string fieldName in fieldNames)
            {
                record.Put($"{outputPrefix}{fieldName}_count", bins.CountIn(fieldName, bin));
            }

            sink.Emit(record);
        }
    }
}
