namespace Snip.Miller.Verbs.Sampling;

/// <summary>Keeps a random sample of each group's records and emits the samples at the end of the stream, group by group in first-seen order.</summary>
/// <param name="sampleCount">How many records to keep of each group.</param>
/// <param name="groupingKey">Tells which group a record is in; a record in none is dropped.</param>
/// <param name="draws">The run's random numbers.</param>
internal sealed class SampleTransformer(long sampleCount, GroupingKey groupingKey, IVerbRandomDraws draws) : IRecordTransformer
{
    /// <summary>The longest slice of pointers Go can make on a 64-bit processor (2**48 bytes): mlr makes the whole reservoir at a group's first record.</summary>
    private const long LongestGoSlice = 1L << 45;

    private readonly Dictionary<string, List<HeldRecord>> reservoirsByGroup = new(StringComparer.Ordinal);
    private readonly List<List<HeldRecord>> reservoirs = [];

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        ArgumentNullException.ThrowIfNull(context);
        string? group = groupingKey.Of(record);
        if (group is not null)
        {
            this.KeepOrDrop(this.ReservoirOf(group), new HeldRecord(record, context));
        }
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        ArgumentNullException.ThrowIfNull(sink);
        foreach (HeldRecord held in this.reservoirs.SelectMany(reservoir => reservoir))
        {
            sink.Emit(held.Record, held.Context);
        }
    }

    private List<HeldRecord> ReservoirOf(string group)
    {
        if (this.reservoirsByGroup.TryGetValue(group, out List<HeldRecord>? reservoir))
        {
            return reservoir;
        }

        if (sampleCount > LongestGoSlice)
        {
            throw GoPanic.Of("makeslice: len out of range");
        }

        reservoir = [];
        this.reservoirsByGroup.Add(group, reservoir);
        this.reservoirs.Add(reservoir);
        return reservoir;
    }

    /// <summary>
    /// Keeps the record while the reservoir has room; after that, puts it in the drawn place if there is one. mlr draws
    /// below the record's <c>NR</c>, not below its number in its group.
    /// </summary>
    private void KeepOrDrop(List<HeldRecord> reservoir, HeldRecord held)
    {
        if (reservoir.Count < sampleCount)
        {
            reservoir.Add(held);
            return;
        }

        if (held.Context.RecordNumber == 0)
        {
            throw GoPanic.Of("integer divide by zero");
        }

        long place = draws.NextInt63() % held.Context.RecordNumber;
        if (place < reservoir.Count)
        {
            reservoir[(int)place] = held;
        }
    }
}
