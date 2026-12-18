using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Stats.Step;

/// <summary>
/// A sliding window of records around the current one, as mlr 6.24.0's <c>utils.TWindowKeeper</c>:
/// <c>n</c> records back, the current record, and <c>m</c> records forward. With records forward,
/// the current record trails the newest by <c>m</c>.
/// </summary>
/// <param name="numberBackward">How many records back are kept.</param>
/// <param name="numberForward">How many records forward are kept.</param>
internal sealed class RecordWindow(int numberBackward, int numberForward)
{
    private readonly MillerMap?[] backward = new MillerMap?[numberBackward];
    private readonly MillerMap?[] forward = new MillerMap?[numberForward];
    private MillerMap? current;

    /// <summary>Shifts the window by one record, <see langword="null"/> at end of stream.</summary>
    /// <param name="record">The newest record.</param>
    public void Ingest(MillerMap? record)
    {
        for (int index = numberBackward - 1; index > 0; index--)
        {
            this.backward[index] = this.backward[index - 1];
        }

        if (numberBackward > 0)
        {
            this.backward[0] = this.current;
        }

        if (numberForward == 0)
        {
            this.current = record;
            return;
        }

        this.current = this.forward[0];
        Array.Copy(this.forward, 1, this.forward, 0, numberForward - 1);
        this.forward[numberForward - 1] = record;
    }

    /// <summary>Gets a record by offset from the current one: 0 is current, negative back, positive forward.</summary>
    /// <param name="offset">The offset, within the window.</param>
    /// <returns>The record, or <see langword="null"/> where there is none yet.</returns>
    public MillerMap? Get(int offset)
    {
        if (offset == 0)
        {
            return this.current;
        }

        return offset > 0 ? this.forward[offset - 1] : this.backward[-offset - 1];
    }
}
