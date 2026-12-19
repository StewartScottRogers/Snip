using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

/// <summary>
/// <c>nest --explode --pairs --across-records</c>: one record per piece of the field's value, the
/// piece's key and value (or the field's name and the piece, when it has no pair separator) in the
/// field's place. An empty value gives no records.
/// </summary>
/// <param name="selector">The field (the first match of <c>-r</c>).</param>
/// <param name="fieldSeparator">The nested field separator.</param>
/// <param name="pairSeparator">The nested pair separator.</param>
internal sealed class NestExplodePairsAcrossRecordsTransformer(NestFieldSelector selector, string fieldSeparator, string pairSeparator) : IRecordTransformer
{
    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        IReadOnlyList<string> fieldNames = selector.Select(record);
        if (fieldNames.Count == 0)
        {
            sink.Emit(record);
            return;
        }

        string fieldName = fieldNames[0];
        foreach (string piece in GoStrings.SplitNonEmpty(RecordText.Of(record.Get(fieldName)), fieldSeparator))
        {
            sink.Emit(RecordSplicing.Replace(record.Copy(), fieldName, [NestPairs.Split(fieldName, piece, pairSeparator)]));
        }
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }
}
