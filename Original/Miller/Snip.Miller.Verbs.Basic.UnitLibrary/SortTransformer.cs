using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Basic;

/// <summary>
/// <c>sort</c>'s record transformer: records are grouped by their sort-field values, the groups
/// sorted at end of stream, and records lacking a sort field follow in arrival order.
/// </summary>
/// <param name="fieldNames">The sort fields.</param>
/// <param name="comparers">Each sort field's order.</param>
/// <param name="moveToHead">Whether the sort fields move to the start of each record (<c>-b</c>).</param>
internal sealed class SortTransformer(IReadOnlyList<string> fieldNames, IReadOnlyList<Comparison<MillerValue>> comparers, bool moveToHead) : IRecordTransformer
{
    /// <summary>Go's <c>sort.Slice</c> sorts this many or fewer by insertion sort.</summary>
    private const int InsertionSortLimit = 12;

    private readonly List<SortGroup> groups = [];
    private readonly Dictionary<string, SortGroup> groupsByKey = new(StringComparer.Ordinal);
    private readonly List<HeldRecord> spill = [];

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        if (moveToHead)
        {
            foreach (string name in fieldNames.Reverse().Where(record.Contains))
            {
                MillerValue value = record.Get(name);
                record.Remove(name);
                record.PutAtStart(name, value);
            }
        }

        if (!RecordValues.TrySelect(record, fieldNames, out string key, out List<MillerValue> values))
        {
            this.spill.Add(new HeldRecord(record, context));
            return;
        }

        if (!this.groupsByKey.TryGetValue(key, out SortGroup? group))
        {
            group = new SortGroup(values);
            this.groupsByKey[key] = group;
            this.groups.Add(group);
        }

        group.Records.Add(new HeldRecord(record, context));
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        IEnumerable<SortGroup> sorted = this.groups.Count <= InsertionSortLimit ? this.InsertionSorted() : this.StablySorted(sink.Cancellation);
        foreach (HeldRecord held in sorted.SelectMany(group => group.Records).Concat(this.spill))
        {
            sink.Emit(held.Record, held.Context);
        }
    }

    private SortGroup[] StablySorted(CancellationToken cancellation)
    {
        try
        {
            return [.. this.groups.Order(Comparer<SortGroup>.Create((left, right) =>
            {
                cancellation.ThrowIfCancellationRequested();
                return this.Compare(left, right);
            }))];
        }
        catch (InvalidOperationException exception) when (exception.InnerException is OperationCanceledException)
        {
            // .NET wraps whatever a comparer throws.
            throw new OperationCanceledException(exception.Message, exception, cancellation);
        }
    }

    /// <summary>Sorts as Go's insertion sort does, which matters when the comparers tie or disagree with themselves.</summary>
    private List<SortGroup> InsertionSorted()
    {
        List<SortGroup> sorted = [.. this.groups];
        for (int i = 1; i < sorted.Count; i++)
        {
            for (int j = i; j > 0 && this.Compare(sorted[j], sorted[j - 1]) < 0; j--)
            {
                (sorted[j], sorted[j - 1]) = (sorted[j - 1], sorted[j]);
            }
        }

        return sorted;
    }

    private int Compare(SortGroup left, SortGroup right)
    {
        for (int k = 0; k < comparers.Count; k++)
        {
            int order = comparers[k](left.Values[k], right.Values[k]);
            if (order != 0)
            {
                return order;
            }
        }

        return 0;
    }

    /// <summary>The records sharing one set of sort-field values.</summary>
    /// <param name="Values">The sort-field values.</param>
    private sealed record SortGroup(List<MillerValue> Values)
    {
        // Often the sort-field values are all different, and a list otherwise starts with room for four records.
        public List<HeldRecord> Records { get; } = new(1);
    }
}
