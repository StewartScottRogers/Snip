namespace Snip.Miller.Verbs.Records;

/// <summary>Passes one of every so many records of each group and drops the others.</summary>
/// <param name="factor">How many records of a group one is passed of; positive.</param>
/// <param name="keptRemainder">Which of them passes, from 0.</param>
/// <param name="groupOf">Gives a record's group, or <see langword="null"/> to drop the record uncounted.</param>
internal sealed class DecimateTransformer(long factor, long keptRemainder, Func<MillerMap, string?> groupOf) : IRecordTransformer
{
    private readonly Dictionary<string, long> countsByGroup = new(StringComparer.Ordinal);

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        ArgumentNullException.ThrowIfNull(sink);
        string? group = groupOf(record);
        if (group is null)
        {
            return;
        }

        long count = this.countsByGroup.GetValueOrDefault(group);
        this.countsByGroup[group] = count + 1;
        if (count % factor == keptRemainder)
        {
            sink.Emit(record);
        }
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }
}
