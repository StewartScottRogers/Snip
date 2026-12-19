using Snip.Miller.Records;
using Snip.Miller.Verbs.Stats.Values;

namespace Snip.Miller.Verbs.Stats.CountDistinct;

/// <summary>
/// mlr 6.24.0's <c>count-distinct -n</c>: at end of stream, one record <c>count=</c> the number of
/// distinct combinations of the chosen fields' values. The field is always <c>count</c>; Miller
/// ignores <c>-o</c> here.
/// </summary>
/// <param name="chooser">Chooses the fields to group by.</param>
internal sealed class CountDistinctNumberOnlyTransformer(CountDistinctFieldChooser chooser) : IRecordTransformer
{
    private readonly HashSet<string> groupingKeys = new(StringComparer.Ordinal);

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        if (RecordSelection.TrySelect(record, chooser.FieldNamesFor(record), out string groupingKey, out _))
        {
            this.groupingKeys.Add(groupingKey);
        }
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        MillerMap output = new();
        output.Put("count", MillerValue.FromInt(this.groupingKeys.Count));
        sink.Emit(output);
    }
}
