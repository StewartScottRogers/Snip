namespace Snip.Miller.Verbs.Values;

/// <summary>Replaces the value of each accepted field, in its place, with what a function makes of it.</summary>
/// <param name="acceptsField">Tells by its name whether a field is changed.</param>
/// <param name="change">Gives the new value for the old one.</param>
internal sealed class FieldValueTransformer(Func<string, bool> acceptsField, Func<MillerValue, MillerValue> change) : IRecordTransformer
{
    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        foreach (string name in record.Names)
        {
            if (acceptsField(name))
            {
                record.Put(name, change(record.Get(name)));
            }
        }

        sink.Emit(record);
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }
}
