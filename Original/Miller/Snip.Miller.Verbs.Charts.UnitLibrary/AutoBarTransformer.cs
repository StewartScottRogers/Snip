namespace Snip.Miller.Verbs.Charts;

/// <summary>
/// <c>bar --auto</c>: holds every record, finds each named field's lowest and highest number, and then emits the records
/// with bars between those, which stand in brackets around each bar. A bar is drawn only when its record goes on.
/// </summary>
/// <param name="fieldNames">The fields.</param>
/// <param name="drawing">Draws the bars.</param>
/// <param name="formatNumber">The DSL's <c>fmtnum</c>, for the limits as Go's <c>%g</c>.</param>
internal sealed class AutoBarTransformer(IReadOnlyList<string> fieldNames, BarDrawing drawing, VerbBuiltInFunction formatNumber) : IRecordTransformer
{
    private static readonly MillerValue ShortestFormat = MillerValue.FromString("%g");

    private readonly Queue<(MillerMap Record, RecordContext Context)> held = new();
    private readonly Dictionary<string, ValueRange> ranges = fieldNames.Distinct(StringComparer.Ordinal).ToDictionary(name => name, _ => new ValueRange(), StringComparer.Ordinal);

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        this.held.Enqueue((record, context));
        foreach ((string fieldName, ValueRange range) in this.ranges)
        {
            if (GoArithmetic.TryGetNumber(record.Get(fieldName), out double number))
            {
                range.Include(number);
            }
        }
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        Dictionary<string, (string Low, string High)> limits = this.ranges.ToDictionary(
            range => range.Key,
            range => (this.TextOf(range.Value.Low), this.TextOf(range.Value.High)),
            StringComparer.Ordinal);
        while (this.held.TryDequeue(out (MillerMap Record, RecordContext Context) next))
        {
            foreach ((string fieldName, ValueRange range) in this.ranges)
            {
                if (GoArithmetic.TryGetNumber(next.Record.Get(fieldName), out double number))
                {
                    (string low, string high) = limits[fieldName];
                    next.Record.Put(fieldName, MillerValue.FromString($"[{low}]{drawing.Draw(number, range.Low, range.High)}[{high}]"));
                }
            }

            sink.Emit(next.Record, next.Context);
        }
    }

    private string TextOf(double limit) => formatNumber(MillerValue.FromFloat(limit), ShortestFormat).OutputText;
}
