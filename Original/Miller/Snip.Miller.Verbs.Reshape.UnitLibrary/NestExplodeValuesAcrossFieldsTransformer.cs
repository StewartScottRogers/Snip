using System.Globalization;
using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

/// <summary><c>nest --explode --values --across-fields</c>: each field's value becomes fields <c>{name}_1</c>, <c>{name}_2</c> and so on in its place.</summary>
/// <param name="selector">The fields.</param>
/// <param name="fieldSeparator">The nested field separator.</param>
internal sealed class NestExplodeValuesAcrossFieldsTransformer(NestFieldSelector selector, string fieldSeparator) : IRecordTransformer
{
    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        MillerMap exploded = record;
        foreach (string fieldName in selector.Select(record))
        {
            string[] pieces = GoStrings.Split(RecordText.Of(exploded.Get(fieldName)), fieldSeparator);
            exploded = RecordSplicing.Replace(exploded, fieldName, pieces.Select((piece, index) => Numbered(fieldName, index, piece)));
        }

        sink.Emit(exploded);
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }

    private static KeyValuePair<string, MillerValue> Numbered(string fieldName, int index, string piece) =>
        new(fieldName + "_" + (index + 1).ToString(CultureInfo.InvariantCulture), MillerValue.FromString(piece));
}
