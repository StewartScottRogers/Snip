using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Join;

/// <summary>
/// The default join (Go's half-streaming join): at the first right record, or at end of stream if
/// there is none, the whole left file is read into buckets by join-field values; each right record
/// then pairs with its bucket as it comes. At end of stream, with <c>--ul</c>, the left records no
/// right record paired come out: the unpaired buckets in first-seen order, then the left records
/// that lack a join field.
/// </summary>
/// <param name="options">The join's options.</param>
/// <param name="leftRecordSource">Where the left records come from.</param>
internal sealed class UnsortedJoinTransformer(JoinOptions options, IJoinLeftRecordSource leftRecordSource) : IRecordTransformer
{
    private readonly JoinRecordShaper shaper = new(options);
    private readonly Dictionary<string, JoinBucket> bucketsByKey = new(StringComparer.Ordinal);
    private readonly List<JoinBucket> bucketsInOrder = [];
    private readonly List<LeftRecord> leftUnpairables = [];
    private bool ingested;

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        this.IngestLeftFileOnce();
        if (!JoinFieldValues.TryReadPairable(record, options.RightJoinFieldNames, options.IgnoreEmptyJoinFields, out IReadOnlyList<MillerValue> values)
            || !this.bucketsByKey.TryGetValue(JoinFieldValues.GroupingKey(values), out JoinBucket? bucket))
        {
            this.EmitRightUnpaired(record, context, sink);
            return;
        }

        bucket.WasPaired = true;
        if (options.EmitPairables)
        {
            foreach (LeftRecord left in bucket.Records)
            {
                sink.Emit(this.shaper.Pair(left.Record, record, context));
            }
        }
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        this.IngestLeftFileOnce();
        if (!options.EmitLeftUnpairables)
        {
            return;
        }

        IEnumerable<LeftRecord> unpaired = this.bucketsInOrder.Where(bucket => !bucket.WasPaired).SelectMany(bucket => bucket.Records);
        foreach (LeftRecord left in unpaired.Concat(this.leftUnpairables))
        {
            sink.Emit(this.shaper.LeftUnpaired(left.Record), left.ContextIn(options.LeftFileName));
        }
    }

    private void EmitRightUnpaired(MillerMap record, RecordContext context, IRecordSink sink)
    {
        if (options.EmitRightUnpairables)
        {
            sink.Emit(this.shaper.RightUnpaired(record, context));
        }
    }

    private void IngestLeftFileOnce()
    {
        if (this.ingested)
        {
            return;
        }

        this.ingested = true;
        long number = 0;
        foreach (JoinLeftRecord read in leftRecordSource.ReadLeftRecords(new JoinLeftFile(options.LeftFileName, options.LeftFileFormatFlags)))
        {
            number++;
            this.AddToBucket(new LeftRecord(this.shaper.KeepLeftFields(read.Record), number, read.HeaderFieldNames));
        }
    }

    private void AddToBucket(LeftRecord left)
    {
        if (!JoinFieldValues.TryReadPairable(left.Record, options.LeftJoinFieldNames, options.IgnoreEmptyJoinFields, out IReadOnlyList<MillerValue> values))
        {
            this.leftUnpairables.Add(left);
            return;
        }

        string key = JoinFieldValues.GroupingKey(values);
        if (!this.bucketsByKey.TryGetValue(key, out JoinBucket? bucket))
        {
            bucket = new JoinBucket(values);
            this.bucketsByKey.Add(key, bucket);
            this.bucketsInOrder.Add(bucket);
        }

        bucket.Records.Add(left);
    }
}
