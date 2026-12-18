using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Basic;

/// <summary>
/// <c>label</c>'s record transformer (Miller's <c>Mlrmap.Label</c>): the first n fields take the
/// new names, and a later field whose name one of them took is dropped.
/// </summary>
/// <param name="newNames">The new names, unique.</param>
internal sealed class LabelTransformer(IReadOnlyList<string> newNames) : IRecordTransformer
{
    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        MillerMap labelled = new();
        int position = 0;
        foreach (KeyValuePair<string, MillerValue> field in record)
        {
            string name = position < newNames.Count ? newNames[position] : field.Key;
            if (position < newNames.Count || !labelled.Contains(name))
            {
                labelled.Put(name, field.Value);
            }

            position++;
        }

        sink.Emit(labelled);
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }
}
