namespace Snip.Miller.Verbs.Fields;

/// <summary>Gives every record the same fields in the same order: a field it lacks is filled in, a field not named is dropped.</summary>
/// <param name="names">The names, in order.</param>
/// <param name="filler">The value of a field a record lacks.</param>
internal sealed class TemplateTransformer(IReadOnlyList<string> names, MillerValue filler) : IRecordTransformer
{
    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(sink);
        MillerMap filled = new();
        foreach (string name in names)
        {
            filled.Put(name, record.Contains(name) ? record.Get(name) : filler);
        }

        sink.Emit(filled);
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }
}
