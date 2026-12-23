namespace Snip.Miller.Verbs.Charts;

/// <summary>Holds the named fields' values, and at the end emits one record for each field with their number, range and sparkline.</summary>
/// <param name="fieldNames">The fields. mlr collects a field once for each time it is named.</param>
/// <param name="drawSparkline">The DSL's <c>sparkline</c>, which gives an error when a value is not a number.</param>
internal sealed class SparklineTransformer(IReadOnlyList<string> fieldNames, VerbBuiltInFunction drawSparkline) : IRecordTransformer
{
    private readonly Dictionary<string, List<MillerValue>> valuesByField =
        fieldNames.Distinct(StringComparer.Ordinal).ToDictionary(name => name, _ => new List<MillerValue>(), StringComparer.Ordinal);

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        foreach (string fieldName in fieldNames.Where(record.Contains))
        {
            this.valuesByField[fieldName].Add(record.Get(fieldName));
        }
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        foreach (string fieldName in fieldNames)
        {
            sink.Emit(this.Summarize(fieldName));
        }
    }

    private MillerMap Summarize(string fieldName)
    {
        List<MillerValue> values = this.valuesByField[fieldName];
        MillerMap record = new();
        record.Put("field", MillerValue.FromString(fieldName));
        record.Put("n", MillerValue.FromInt(values.Count));
        MillerValue sparkline = drawSparkline(MillerValue.FromArray(values));
        if (values.Count > 0 && sparkline.Kind != MillerValueKind.Error)
        {
            ValueRange range = new();
            foreach (MillerValue value in values)
            {
                _ = GoArithmetic.TryGetNumber(value, out double number);
                range.Include(number);
            }

            record.Put("lo", MillerValue.FromFloat(range.Low));
            record.Put("hi", MillerValue.FromFloat(range.High));
        }

        record.Put("sparkline", sparkline);
        return record;
    }
}
