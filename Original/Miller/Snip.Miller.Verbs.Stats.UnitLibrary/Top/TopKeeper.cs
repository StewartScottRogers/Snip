using Snip.Miller.Records;
using Snip.Miller.Verbs.Stats.Values;

namespace Snip.Miller.Verbs.Stats.Top;

/// <summary>
/// Keeps the <c>n</c> largest (or smallest) values seen, with their records, as mlr 6.24.0's
/// <c>utils.TopKeeper</c> does: a sorted array filled by Miller's own binary search, so ties land
/// where Miller puts them.
/// </summary>
internal sealed class TopKeeper
{
    private readonly MillerValue[] values;
    private readonly MillerMap?[] records;
    private readonly bool keepLargest;

    /// <summary>Initializes a new instance of the <see cref="TopKeeper"/> class.</summary>
    /// <param name="capacity">How many values to keep.</param>
    /// <param name="keepLargest">Whether to keep the largest values rather than the smallest.</param>
    public TopKeeper(int capacity, bool keepLargest)
    {
        this.values = new MillerValue[capacity];
        this.records = new MillerMap?[capacity];
        this.keepLargest = keepLargest;
    }

    /// <summary>Gets how many values are kept so far.</summary>
    public int Size { get; private set; }

    /// <summary>Gets the kept value at a rank, from 0.</summary>
    /// <param name="rank">The rank.</param>
    /// <returns>The value.</returns>
    public MillerValue ValueAt(int rank) => this.values[rank];

    /// <summary>Gets the kept record at a rank, from 0.</summary>
    /// <param name="rank">The rank.</param>
    /// <returns>The record, or <see langword="null"/> when records are not kept.</returns>
    public MillerMap? RecordAt(int rank) => this.records[rank];

    /// <summary>Offers a value, and its record when whole records are kept.</summary>
    /// <param name="value">The value.</param>
    /// <param name="record">A copy of the record, or <see langword="null"/>.</param>
    public void Add(MillerValue value, MillerMap? record)
    {
        int destination = this.FindInsertionIndex(value);
        int capacity = this.values.Length;
        if (this.Size < capacity)
        {
            this.ShiftDown(destination, this.Size - 1);
            this.Size++;
        }
        else
        {
            if (destination >= capacity)
            {
                return;
            }

            this.ShiftDown(destination, this.Size - 2);
        }

        this.values[destination] = value;
        this.records[destination] = record;
    }

    private void ShiftDown(int destination, int last)
    {
        for (int index = last; index >= destination; index--)
        {
            this.values[index + 1] = this.values[index];
            this.records[index + 1] = this.records[index];
        }
    }

    // Miller's BsearchMlrvalArrayFor{Descending,Ascending}Insert: "before" means greater when keeping the largest.
    private int FindInsertionIndex(MillerValue value)
    {
        int size = this.Size;
        if (size == 0)
        {
            return 0;
        }

        int low = 0;
        int high = size - 1;
        if (this.Order(value, this.values[0]) < 0)
        {
            return 0;
        }

        if (this.Order(value, this.values[high]) > 0)
        {
            return size;
        }

        return this.Search(value, low, high);
    }

    private int Search(MillerValue value, int low, int high)
    {
        int middle = (high + low) / 2;
        while (low < high)
        {
            int order = this.Order(value, this.values[middle]);
            if (order == 0)
            {
                return middle;
            }

            (low, high) = order < 0 ? (low, middle) : (middle, high);
            int newMiddle = (high + low) / 2;
            if (middle == newMiddle)
            {
                return this.Settle(value, high);
            }

            middle = newMiddle;
        }

        return low;
    }

    // Go first tests value >= array[lo] and returns lo; that never holds here, since every low
    // but 0 was compared and found strictly before the value, and 0 is always compared before
    // the search settles, so only the test against high is kept.
    private int Settle(MillerValue value, int high)
    {
        return this.Order(value, this.values[high]) <= 0 ? high : high + 1;
    }

    private int Order(MillerValue value, MillerValue kept)
    {
        int comparison = MillerCollation.Compare(value, kept);
        return this.keepLargest ? -comparison : comparison;
    }
}
