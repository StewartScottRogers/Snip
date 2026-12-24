using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

/// <summary>
/// <c>unsparsify</c> without <c>-f</c> or a header flag: holds every record to the end of the stream,
/// then emits each with the union of all records' field names, in first-seen order, filling the
/// fields a record lacks and with the context it was read with.
/// </summary>
/// <param name="filler">The value for a field a record lacks (<c>--fill-with</c>).</param>
internal sealed class UnsparsifyAllTransformer(MillerValue filler) : IRecordTransformer
{
    private readonly List<(MillerMap Record, RecordContext Context)> records = [];
    private readonly MillerMap fieldNamesSeen = new();

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        foreach (string fieldName in record.Names)
        {
            this.fieldNamesSeen.Put(fieldName, MillerValue.Absent);
        }

        this.records.Add((record, context));
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        foreach ((MillerMap record, RecordContext ownContext) in this.records)
        {
            MillerMap unsparsified = new();
            foreach (string fieldName in this.fieldNamesSeen.Names)
            {
                unsparsified.Put(fieldName, record.Contains(fieldName) ? record.Get(fieldName) : filler);
            }

            sink.Emit(unsparsified, ownContext);
        }

        this.records.Clear();
    }
}
