using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Join;

/// <summary>
/// The sorted join, <c>-s</c> (Go's doubly-streaming join): left and right records are stepped
/// forward together, so only one bucket of left records is held at a time. Records come out as
/// mlr 6.24.0 emits them: for each right record, first the left records it stepped past unpaired
/// (with <c>--ul</c>), then the right record unpaired (with <c>--ur</c>) or its pairs.
/// </summary>
internal sealed class SortedJoinTransformer : IRecordTransformer
{
    private readonly JoinOptions options;
    private readonly JoinRecordShaper shaper;
    private readonly JoinBucketKeeper keeper;

    /// <summary>Initializes a new instance of the <see cref="SortedJoinTransformer"/> class.</summary>
    /// <param name="options">The join's options.</param>
    /// <param name="leftRecordSource">Where the left records come from.</param>
    internal SortedJoinTransformer(JoinOptions options, IJoinLeftRecordSource leftRecordSource)
    {
        this.options = options;
        this.shaper = new JoinRecordShaper(options);
        this.keeper = new JoinBucketKeeper(ReadLeftRecordsLazily(options, leftRecordSource), options.LeftJoinFieldNames, options.IgnoreEmptyJoinFields, this.shaper.KeepLeftFields);
    }

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        bool isPaired = JoinFieldValues.TryReadPairable(record, this.options.RightJoinFieldNames, this.options.IgnoreEmptyJoinFields, out IReadOnlyList<MillerValue> values)
            && this.keeper.FindJoinBucket(values);
        this.EmitOrReleaseLeftUnpaireds(sink);
        if (!isPaired)
        {
            if (this.options.EmitRightUnpairables)
            {
                sink.Emit(this.shaper.RightUnpaired(record, context));
            }

            return;
        }

        if (this.options.EmitPairables)
        {
            foreach (LeftRecord left in this.keeper.Bucket.Records)
            {
                sink.Emit(this.shaper.Pair(left.Record, record, context));
            }
        }
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
        this.keeper.FinishRight();
        this.EmitOrReleaseLeftUnpaireds(sink);
    }

    private static IEnumerable<JoinLeftRecord> ReadLeftRecordsLazily(JoinOptions options, IJoinLeftRecordSource leftRecordSource)
    {
        foreach (JoinLeftRecord left in leftRecordSource.ReadLeftRecords(new JoinLeftFile(options.LeftFileName, options.LeftFileFormatFlags)))
        {
            yield return left;
        }
    }

    private void EmitOrReleaseLeftUnpaireds(IRecordSink sink)
    {
        if (!this.options.EmitLeftUnpairables)
        {
            this.keeper.ReleaseLeftUnpaireds();
            return;
        }

        foreach (LeftRecord left in this.keeper.TakeLeftUnpaireds())
        {
            sink.Emit(this.shaper.LeftUnpaired(left.Record), left.ContextIn(this.options.LeftFileName));
        }
    }
}
