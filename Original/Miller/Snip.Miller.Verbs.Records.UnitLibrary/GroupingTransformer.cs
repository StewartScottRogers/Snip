namespace Snip.Miller.Verbs.Records;

/// <summary>
/// Holds the records in groups and, at the end of the stream, emits the groups in the order their first records came,
/// each record with its own context. <c>group-by</c> and <c>group-like</c> differ only in what makes a group.
/// </summary>
/// <param name="groupOf">Gives a record's group, or <see langword="null"/> to drop the record.</param>
internal sealed class GroupingTransformer(Func<MillerMap, string?> groupOf) : IRecordTransformer
{
    private readonly Dictionary<string, List<HeldRecord>> groupsByKey = new(StringComparer.Ordinal);
    private readonly List<List<HeldRecord>> groups = [];

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        string? key = groupOf(record);
        if (key is null)
        {
            return;
        }

        if (!this.groupsByKey.TryGetValue(key, out List<HeldRecord>? group))
        {
            group = [];
            this.groupsByKey.Add(key, group);
            this.groups.Add(group);
        }

        group.Add(new HeldRecord(record, context));
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        ArgumentNullException.ThrowIfNull(sink);
        foreach (HeldRecord held in this.groups.SelectMany(group => group))
        {
            sink.Emit(held.Record, held.Context);
        }
    }
}
