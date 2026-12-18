using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

/// <summary>
/// <c>fill-down</c>: a field missing from a record (absent, or empty unless <c>-a</c>) takes the last
/// value a record before it had there, if any; a filled absent field goes at the record's end.
/// </summary>
/// <param name="fieldNames">The fields to fill (<c>-f</c>), or <see langword="null"/> for every field of each record (<c>--all</c>).</param>
/// <param name="onlyIfAbsent">Whether only an absent field counts as missing (<c>-a</c>).</param>
internal sealed class FillDownTransformer(IReadOnlyList<string>? fieldNames, bool onlyIfAbsent) : IRecordTransformer
{
    private readonly Dictionary<string, MillerValue> lastPresentValues = new(StringComparer.Ordinal);

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        foreach (string fieldName in fieldNames ?? [.. record.Names])
        {
            this.FillOne(record, fieldName);
        }

        sink.Emit(record);
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }

    private void FillOne(MillerMap record, string fieldName)
    {
        MillerValue value = record.Get(fieldName);
        if (this.IsPresent(value))
        {
            this.lastPresentValues[fieldName] = value.DeepCopy();
        }
        else if (this.lastPresentValues.TryGetValue(fieldName, out MillerValue? previous))
        {
            record.Put(fieldName, previous.DeepCopy());
        }
    }

    private bool IsPresent(MillerValue value) =>
        value.Kind != MillerValueKind.Absent && (onlyIfAbsent || value.Kind != MillerValueKind.Empty);
}
