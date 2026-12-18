using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Stats.Step;

/// <summary>
/// The last <c>n</c> values of a field, as mlr 6.24.0's <c>tValueRing</c> for <c>delta_n</c>,
/// <c>ratio_n</c> and <c>shift_lag_n</c>. It holds only the values seen, so a huge <c>n</c> costs
/// nothing until the values arrive.
/// </summary>
/// <param name="size">How many values back.</param>
internal sealed class ValueRing(long size)
{
    private readonly Queue<MillerValue?> values = new();

    /// <summary>Pushes a value, <see langword="null"/> for none, and gives the one <c>n</c> back.</summary>
    /// <param name="value">The value.</param>
    /// <param name="valueBack">The value pushed <c>n</c> pushes ago, or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> once <c>n</c> values have been pushed before this one.</returns>
    public bool Push(MillerValue? value, out MillerValue? valueBack)
    {
        this.values.Enqueue(value);
        bool full = this.values.Count > size;
        valueBack = full ? this.values.Dequeue() : null;
        return full;
    }
}
