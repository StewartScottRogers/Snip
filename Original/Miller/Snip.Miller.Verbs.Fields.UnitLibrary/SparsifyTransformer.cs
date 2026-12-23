namespace Snip.Miller.Verbs.Fields;

/// <summary>Drops the fields whose value is the filler.</summary>
/// <param name="filler">The text of the values to drop.</param>
/// <param name="names">The fields to look at, or <see langword="null"/> for all of them.</param>
/// <param name="valueText">Gives a value's text, to compare with the filler.</param>
internal sealed class SparsifyTransformer(string filler, IReadOnlySet<string>? names, ValueText valueText) : IRecordTransformer
{
    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(sink);
        MillerMap kept = new();
        foreach ((string name, MillerValue value) in record)
        {
            bool isLookedAt = names is null || names.Contains(name);
            if (!isLookedAt || valueText.Of(value) != filler)
            {
                kept.Put(name, value);
            }
        }

        sink.Emit(kept);
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }
}
