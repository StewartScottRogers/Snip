using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

/// <summary>
/// <c>unsparsify -f</c>, <c>--from-header</c> and <c>--only-header</c>: each record is emitted at once,
/// with the named fields (and the header's fields) it lacks added at its end.
/// </summary>
/// <param name="filler">The value for a field a record lacks (<c>--fill-with</c>).</param>
/// <param name="fieldNames">The fields every record gets (<c>-f</c>).</param>
/// <param name="fromHeader">Whether every record gets its header's fields too (<c>--from-header</c>).</param>
/// <param name="onlyHeader">Whether a record keeps only its header's fields, in header order (<c>--only-header</c>).</param>
internal sealed class UnsparsifyStreamingTransformer(MillerValue filler, IReadOnlyList<string> fieldNames, bool fromHeader, bool onlyHeader) : IRecordTransformer
{
    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        IReadOnlyList<string>? header = context.HeaderFieldNames;
        if (fromHeader && header is not null)
        {
            this.FillFromHeader(record, header);
        }

        foreach (string fieldName in fieldNames)
        {
            this.FillIfAbsent(record, fieldName);
        }

        sink.Emit(record);
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }

    private void FillFromHeader(MillerMap record, IReadOnlyList<string> header)
    {
        foreach (string fieldName in header)
        {
            if (!this.FillIfAbsent(record, fieldName) && onlyHeader)
            {
                MoveToEnd(record, fieldName);
            }
        }

        if (onlyHeader)
        {
            while (record.Count > header.Count)
            {
                record.Remove(record.Names[0]);
            }
        }
    }

    private bool FillIfAbsent(MillerMap record, string fieldName)
    {
        if (record.Contains(fieldName))
        {
            return false;
        }

        record.Put(fieldName, filler);
        return true;
    }

    private static void MoveToEnd(MillerMap record, string fieldName)
    {
        MillerValue value = record.Get(fieldName);
        record.Remove(fieldName);
        record.Put(fieldName, value);
    }
}
