using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

/// <summary>
/// <c>nest --explode --pairs --across-fields</c>: each field's value becomes one field per piece in its
/// place, the piece's key and value (or the field's name and the piece, when it has no pair separator).
/// </summary>
/// <param name="selector">The fields.</param>
/// <param name="fieldSeparator">The nested field separator.</param>
/// <param name="pairSeparator">The nested pair separator.</param>
internal sealed class NestExplodePairsAcrossFieldsTransformer(NestFieldSelector selector, string fieldSeparator, string pairSeparator) : IRecordTransformer
{
    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        MillerMap exploded = record;
        foreach (string fieldName in selector.Select(record))
        {
            string[] pieces = GoStrings.SplitNonEmpty(RecordText.Of(exploded.Get(fieldName)), fieldSeparator);
            exploded = RecordSplicing.Replace(exploded, fieldName, pieces.Select(piece => NestPairs.Split(fieldName, piece, pairSeparator)));
        }

        sink.Emit(exploded);
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }
}
