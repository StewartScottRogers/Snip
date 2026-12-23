namespace Snip.Miller.Verbs.Fields;

/// <summary>Sorts each record's fields by name, and with <c>-r</c> those of the maps in it, however deep; a map inside an array stays as it is.</summary>
/// <param name="sortNames">Sorts names in place.</param>
/// <param name="sortsMapsWithin">Whether maps in the record are sorted too.</param>
internal sealed class SortWithinRecordsTransformer(Action<string[]> sortNames, bool sortsMapsWithin) : IRecordTransformer
{
    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(sink);
        MillerMap sorted = new();

        // A stack of its own, so that input nested without end cannot use up the thread's.
        Stack<(MillerMap Source, MillerMap Target)> pending = new([(record, sorted)]);
        while (pending.TryPop(out (MillerMap Source, MillerMap Target) next))
        {
            this.SortInto(next.Source, next.Target, pending);
        }

        sink.Emit(sorted);
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }

    private void SortInto(MillerMap source, MillerMap target, Stack<(MillerMap Source, MillerMap Target)> pending)
    {
        string[] names = [.. source.Names];
        sortNames(names);
        foreach (string name in names)
        {
            MillerValue value = source.Get(name);
            if (sortsMapsWithin && value.Kind == MillerValueKind.Map)
            {
                MillerMap sortedMap = new();
                pending.Push((value.MapValue, sortedMap));
                value = MillerValue.FromMap(sortedMap);
            }

            target.Put(name, value);
        }
    }
}
