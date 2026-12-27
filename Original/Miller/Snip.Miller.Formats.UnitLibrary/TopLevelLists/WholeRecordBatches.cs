using Snip.Miller.Records;

namespace Snip.Miller.Formats.TopLevelLists;

/// <summary>
/// Holds the records of JSON or YAML input back until a batch is full or the input has ended, because mlr 6.24.0 loses the batch in hand when it meets an error there.
/// </summary>
/// <param name="recordsPerBatch">How many records are a batch (<c>--records-per-batch</c>). No room is set aside for them beforehand.</param>
internal sealed class WholeRecordBatches(long recordsPerBatch)
{
    private List<MillerMap> held = [];

    /// <summary>Gets how many records have been read and not given: after an error, how many were lost.</summary>
    public int HeldCount => this.held.Count;

    /// <summary>Gives the records on, a whole batch at a time.</summary>
    /// <param name="records">The records.</param>
    /// <returns>The same records, without those of a batch that ends in an error, which goes on to the caller.</returns>
    public IEnumerable<MillerMap> GiveOn(IEnumerable<MillerMap> records)
    {
        foreach (MillerMap record in records)
        {
            this.held.Add(record);
            if (this.held.Count < recordsPerBatch)
            {
                continue;
            }

            foreach (MillerMap whole in this.TakeHeld())
            {
                yield return whole;
            }
        }

        foreach (MillerMap last in this.TakeHeld())
        {
            yield return last;
        }
    }

    private List<MillerMap> TakeHeld()
    {
        List<MillerMap> batch = this.held;
        this.held = [];
        return batch;
    }
}
