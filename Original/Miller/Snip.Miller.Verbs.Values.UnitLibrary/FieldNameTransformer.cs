namespace Snip.Miller.Verbs.Values;

/// <summary>
/// Makes each record anew with changed field names and values. Of two fields that get the same name, the later one's
/// value takes the earlier one's place.
/// </summary>
/// <param name="changeName">Gives the new name for the old one.</param>
/// <param name="changeValue">Gives the new value for the old one.</param>
internal sealed class FieldNameTransformer(Func<string, string> changeName, Func<MillerValue, MillerValue> changeValue) : IRecordTransformer
{
    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        MillerMap changed = new();
        foreach ((string name, MillerValue value) in record)
        {
            changed.Put(changeName(name), changeValue(value));
        }

        sink.Emit(changed);
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }
}
