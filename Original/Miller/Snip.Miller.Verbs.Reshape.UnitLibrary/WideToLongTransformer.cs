using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

/// <summary>
/// <c>reshape -i</c> or <c>-r</c> with <c>-o</c>: the selected fields leave the record, and one record is
/// emitted per selected field, the rest of the record followed by the key field (the field's name)
/// and the value field (its value). A record with no selected field is emitted as it is.
/// </summary>
/// <param name="selector">Which fields to pivot.</param>
/// <param name="keyFieldName">The output key field's name.</param>
/// <param name="valueFieldName">The output value field's name.</param>
internal sealed class WideToLongTransformer(WideToLongFieldSelector selector, string keyFieldName, string valueFieldName) : IRecordTransformer
{
    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        IReadOnlyList<string> selected = selector.Select(record);
        if (selected.Count == 0)
        {
            sink.Emit(record);
            return;
        }

        MillerValue[] values = [.. selected.Select(record.Get)];
        foreach (string fieldName in selected)
        {
            record.Remove(fieldName);
        }

        for (int index = 0; index < selected.Count; index++)
        {
            MillerMap pivoted = record.Copy();
            pivoted.Put(keyFieldName, MillerValue.FromString(selected[index]));
            pivoted.Put(valueFieldName, values[index]);
            sink.Emit(pivoted);
        }
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }
}
