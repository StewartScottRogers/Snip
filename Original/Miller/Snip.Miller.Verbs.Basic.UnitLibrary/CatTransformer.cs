using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Basic;

/// <summary><c>cat</c>'s record transformer.</summary>
internal sealed class CatTransformer(CatSettings settings) : IRecordTransformer
{
    private readonly Dictionary<string, long> countsByGroup = new(StringComparer.Ordinal);
    private long counter;

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        if (settings.CounterFieldName.Length > 0)
        {
            this.PrependCounter(record, this.NextCount(record));
        }

        if (settings.DoFileName)
        {
            record.PutAtStart("filename", MillerValue.FromString(context.FileName));
        }

        if (settings.DoFileNumber)
        {
            record.PutAtStart("filenum", MillerValue.FromInt(context.FileNumber));
        }

        sink.Emit(record);
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }

    private long NextCount(MillerMap record)
    {
        if (settings.GroupByFieldNames is null || !RecordValues.TryJoinSelected(record, settings.GroupByFieldNames, out string key))
        {
            return ++this.counter;
        }

        long count = this.countsByGroup.GetValueOrDefault(key) + 1;
        this.countsByGroup[key] = count;
        return count;
    }

    private void PrependCounter(MillerMap record, long count)
    {
        bool numbered = count >= settings.CounterStart && (settings.CounterStep == 1 || (count - settings.CounterStart) % settings.CounterStep == 0);
        record.PutAtStart(settings.CounterFieldName, numbered ? MillerValue.FromInt(count) : MillerValue.Empty);
    }
}
