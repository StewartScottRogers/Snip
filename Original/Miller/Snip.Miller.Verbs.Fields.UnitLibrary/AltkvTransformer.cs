using System.Globalization;

namespace Snip.Miller.Verbs.Fields;

/// <summary>Makes each two values a field: the first is its name, the second its value. A last value without a partner is named by its place in the new record.</summary>
/// <param name="valueText">Gives a value's text, for a name.</param>
internal sealed class AltkvTransformer(ValueText valueText) : IRecordTransformer
{
    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(sink);
        MillerMap paired = new();
        foreach ((int index, MillerValue[] pair) in record.Select(field => field.Value).Chunk(2).Index())
        {
            string name = pair.Length == 2 ? valueText.Of(pair[0]) : (index + 1).ToString(CultureInfo.InvariantCulture);
            paired.Put(name, pair[^1]);
        }

        sink.Emit(paired);
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }
}
