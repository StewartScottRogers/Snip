using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

/// <summary><c>nest --explode --values --across-records</c>: one record per piece of the field's value, the piece in the field's place.</summary>
/// <param name="selector">The field (the first match of <c>-r</c>).</param>
/// <param name="fieldSeparator">The nested field separator.</param>
internal sealed class NestExplodeValuesAcrossRecordsTransformer(NestFieldSelector selector, string fieldSeparator) : IRecordTransformer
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
        foreach (string piece in GoStrings.Split(RecordText.Of(record.Get(fieldName)), fieldSeparator))
        {
            MillerMap exploded = record.Copy();
            exploded.Put(fieldName, MillerValue.FromString(piece));
            sink.Emit(exploded);
        }
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }
}
