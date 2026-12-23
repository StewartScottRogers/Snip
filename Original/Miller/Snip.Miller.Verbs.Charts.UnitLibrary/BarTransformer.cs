namespace Snip.Miller.Verbs.Charts;

/// <summary>Replaces each named field's number with a bar between two given limits, and passes any other value unchanged.</summary>
/// <param name="fieldNames">The fields.</param>
/// <param name="low">The number an empty bar stands for.</param>
/// <param name="high">The number a full bar stands for.</param>
/// <param name="drawing">Draws the bars.</param>
internal sealed class BarTransformer(IReadOnlyList<string> fieldNames, double low, double high, BarDrawing drawing) : IRecordTransformer
{
    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        foreach (string fieldName in fieldNames)
        {
            if (GoArithmetic.TryGetNumber(record.Get(fieldName), out double number))
            {
                record.Put(fieldName, MillerValue.FromString(drawing.Draw(number, low, high)));
            }
        }

        sink.Emit(record);
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }
}
