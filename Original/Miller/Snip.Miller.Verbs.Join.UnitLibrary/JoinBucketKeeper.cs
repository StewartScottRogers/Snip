using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Join;

/// <summary>
/// The sorted join's left side (Go's <c>JoinBucketKeeper</c>): it steps through the left records
/// one bucket of equal join-field values at a time, as far as each right record's values need,
/// comparing values lexically. Left records it steps past unpaired, and those that lack a join
/// field, wait in a list until the transformer takes or drops them. Both sides must be sorted
/// lexically by their join fields, or some records that could pair do not.
/// </summary>
internal sealed class JoinBucketKeeper
{
    private readonly IEnumerable<JoinLeftRecord> leftRecords;
    private readonly IReadOnlyList<string> leftJoinFieldNames;
    private readonly bool ignoreEmptyJoinFields;
    private readonly Func<MillerMap, MillerMap> keepLeftFields;
    private readonly List<LeftRecord> leftUnpaireds = [];
    private IEnumerator<JoinLeftRecord>? reader;
    private bool readerDone;
    private LeftRecord? peek;
    private long recordsRead;
    private bool prefilled;

    /// <summary>Initializes a new instance of the <see cref="JoinBucketKeeper"/> class.</summary>
    /// <param name="leftRecords">The left records, read lazily.</param>
    /// <param name="leftJoinFieldNames">The left join-field names.</param>
    /// <param name="ignoreEmptyJoinFields">Whether a record with an empty join field never pairs.</param>
    /// <param name="keepLeftFields">Applies <c>--lk</c> to each left record as it is read.</param>
    internal JoinBucketKeeper(IEnumerable<JoinLeftRecord> leftRecords, IReadOnlyList<string> leftJoinFieldNames, bool ignoreEmptyJoinFields, Func<MillerMap, MillerMap> keepLeftFields)
    {
        this.leftRecords = leftRecords;
        this.leftJoinFieldNames = leftJoinFieldNames;
        this.ignoreEmptyJoinFields = ignoreEmptyJoinFields;
        this.keepLeftFields = keepLeftFields;
    }

    /// <summary>Gets the current bucket: the left records the last right record was compared with.</summary>
    internal JoinBucket Bucket { get; private set; } = new(null);

    /// <summary>Steps the left side forward to a right record's join-field values.</summary>
    /// <param name="rightFieldValues">The right record's join-field values.</param>
    /// <returns><see langword="true"/> when <see cref="Bucket"/> now holds left records with those values.</returns>
    internal bool FindJoinBucket(IReadOnlyList<MillerValue> rightFieldValues)
    {
        this.PrefillOnce();
        return this.Bucket.LeftFieldValues is not null && this.StepTo(rightFieldValues);
    }

    /// <summary>Takes the end of the right records: every left record not yet paired waits as unpaired.</summary>
    internal void FinishRight()
    {
        this.PrefillOnce();
        if (!this.Bucket.WasPaired)
        {
            this.leftUnpaireds.AddRange(this.Bucket.Records);
        }

        this.Bucket.Records.Clear();
        if (this.peek is LeftRecord waiting)
        {
            this.leftUnpaireds.Add(waiting);
            this.peek = null;
        }

        while (this.Read() is LeftRecord left)
        {
            this.leftUnpaireds.Add(left);
        }
    }

    /// <summary>Takes the left records waiting as unpaired, in file order, and forgets them.</summary>
    /// <returns>The records.</returns>
    internal IReadOnlyList<LeftRecord> TakeLeftUnpaireds()
    {
        LeftRecord[] taken = [.. this.leftUnpaireds];
        this.leftUnpaireds.Clear();
        return taken;
    }

    /// <summary>Drops the left records waiting as unpaired, when <c>--ul</c> is not given.</summary>
    internal void ReleaseLeftUnpaireds() => this.leftUnpaireds.Clear();

    private bool StepTo(IReadOnlyList<MillerValue> rightFieldValues)
    {
        int comparison = JoinFieldValues.CompareLexically(this.Bucket.LeftFieldValues!, rightFieldValues);
        if (comparison < 0)
        {
            this.PrepareForNewJoinBucket(rightFieldValues);
            if (this.peek is not null)
            {
                this.FillNextJoinBucket();
            }

            comparison = this.Bucket.Records.Count > 0 ? JoinFieldValues.CompareLexically(this.Bucket.LeftFieldValues!, rightFieldValues) : 1;
        }

        if (comparison == 0)
        {
            this.Bucket.WasPaired = true;
        }

        return comparison == 0;
    }

    private void PrefillOnce()
    {
        if (this.prefilled)
        {
            return;
        }

        this.prefilled = true;
        this.peek = this.ReadPairable();
        if (this.peek is not null)
        {
            this.FillNextJoinBucket();
        }
    }

    private void PrepareForNewJoinBucket(IReadOnlyList<MillerValue> rightFieldValues)
    {
        if (!this.Bucket.WasPaired)
        {
            this.leftUnpaireds.AddRange(this.Bucket.Records);
        }

        this.Bucket = new JoinBucket(null);
        while (this.peek is LeftRecord left && JoinFieldValues.CompareLexically(JoinFieldValues.Read(left.Record, this.leftJoinFieldNames), rightFieldValues) < 0)
        {
            this.leftUnpaireds.Add(left);
            this.peek = this.ReadPairable();
        }
    }

    private void FillNextJoinBucket()
    {
        LeftRecord first = this.peek!.Value;
        this.Bucket = new JoinBucket(JoinFieldValues.Read(first.Record, this.leftJoinFieldNames));
        this.Bucket.Records.Add(first);
        for (this.peek = this.Read(); this.peek is LeftRecord next; this.peek = this.Read())
        {
            if (!JoinFieldValues.TryReadPairable(next.Record, this.leftJoinFieldNames, this.ignoreEmptyJoinFields, out IReadOnlyList<MillerValue> values))
            {
                this.leftUnpaireds.Add(next);
            }
            else if (JoinFieldValues.CompareLexically(this.Bucket.LeftFieldValues!, values) == 0)
            {
                this.Bucket.Records.Add(next);
            }
            else
            {
                return;
            }
        }
    }

    private LeftRecord? ReadPairable()
    {
        while (this.Read() is LeftRecord left)
        {
            if (JoinFieldValues.TryReadPairable(left.Record, this.leftJoinFieldNames, this.ignoreEmptyJoinFields, out _))
            {
                return left;
            }

            this.leftUnpaireds.Add(left);
        }

        return null;
    }

    private LeftRecord? Read()
    {
        if (this.readerDone)
        {
            return null;
        }

        this.reader ??= this.leftRecords.GetEnumerator();
        if (this.reader.MoveNext())
        {
            this.recordsRead++;
            JoinLeftRecord read = this.reader.Current;
            return new LeftRecord(this.keepLeftFields(read.Record), this.recordsRead, read.HeaderFieldNames);
        }

        this.readerDone = true;
        this.reader.Dispose();
        return null;
    }
}
