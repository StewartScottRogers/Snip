using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

/// <summary><c>fill-empty</c>: every field whose value is the empty string takes the fill value.</summary>
/// <param name="fillValue">The fill value (<c>-v</c>, inferred unless <c>-S</c>).</param>
internal sealed class FillEmptyTransformer(MillerValue fillValue) : IRecordTransformer
{
    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        foreach (string fieldName in record.Names.ToArray())
        {
            if (record.Get(fieldName).Kind == MillerValueKind.Empty)
            {
                record.Put(fieldName, fillValue);
            }
        }

        sink.Emit(record);
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }
}
